from __future__ import annotations

import json
import os
import sys
from pathlib import Path

from PySide6.QtCore import Qt, QUrl
from PySide6.QtGui import QAction, QColor, QDesktopServices, QFont
from PySide6.QtWidgets import (
    QApplication, QCheckBox, QFileDialog, QFrame, QHBoxLayout, QLabel,
    QMainWindow, QMessageBox, QPushButton, QSpinBox, QStackedWidget,
    QTableWidget, QTableWidgetItem, QVBoxLayout, QWidget, QHeaderView,
    QAbstractItemView, QComboBox
)

APP_NAME = "NEON-WALLPAPER"
IMAGE_EXTENSIONS = {".png", ".jpg", ".jpeg", ".bmp", ".webp", ".gif"}
VIDEO_EXTENSIONS = {".mp4", ".mkv", ".mov", ".webm", ".avi", ".wmv", ".m4v"}
SUPPORTED_EXTENSIONS = IMAGE_EXTENSIONS | VIDEO_EXTENSIONS


def app_data_file() -> Path:
    base = Path(os.getenv("APPDATA", Path.home())) / APP_NAME
    base.mkdir(parents=True, exist_ok=True)
    return base / "playlist.json"


class NeonButton(QPushButton):
    def __init__(self, text: str, primary: bool = False):
        super().__init__(text)
        self.setCursor(Qt.CursorShape.PointingHandCursor)
        self.setProperty("primary", primary)


class MainWindow(QMainWindow):
    def __init__(self):
        super().__init__()
        self.setWindowTitle("NEON-WALLPAPER")
        self.resize(1180, 760)
        self.setMinimumSize(900, 620)
        self.media: list[dict[str, str]] = []
        self.is_running = False
        self.is_paused = False
        self._build_ui()
        self._load_playlist()
        self._refresh_table()

    def _build_ui(self):
        root = QWidget()
        root.setObjectName("root")
        outer = QHBoxLayout(root)
        outer.setContentsMargins(0, 0, 0, 0)
        outer.setSpacing(0)

        sidebar = QFrame()
        sidebar.setObjectName("sidebar")
        sidebar.setFixedWidth(218)
        side = QVBoxLayout(sidebar)
        side.setContentsMargins(22, 26, 18, 22)
        side.setSpacing(12)

        brand = QLabel("✦  NEON")
        brand.setObjectName("brand")
        side.addWidget(brand)
        subbrand = QLabel("W A L L P A P E R")
        subbrand.setObjectName("brandSub")
        side.addWidget(subbrand)
        side.addSpacing(38)

        self.nav_library = NeonButton("▦   Медиатека")
        self.nav_library.setObjectName("navActive")
        self.nav_settings = NeonButton("⚙   Настройки")
        self.nav_settings.setObjectName("navButton")
        side.addWidget(self.nav_library)
        side.addWidget(self.nav_settings)
        side.addStretch()

        version = QLabel("DESKTOP EDITION\nPreview build 0.1.0")
        version.setObjectName("muted")
        side.addWidget(version)

        content = QWidget()
        content.setObjectName("content")
        content_layout = QVBoxLayout(content)
        content_layout.setContentsMargins(30, 26, 30, 24)
        content_layout.setSpacing(18)

        top = QHBoxLayout()
        heading_box = QVBoxLayout()
        eyebrow = QLabel("PERSONAL DESKTOP EXPERIENCE")
        eyebrow.setObjectName("eyebrow")
        heading = QLabel("Твоя атмосфера. Твой экран.")
        heading.setObjectName("heading")
        heading_box.addWidget(eyebrow)
        heading_box.addWidget(heading)
        top.addLayout(heading_box)
        top.addStretch()
        self.status_pill = QLabel("●  ГОТОВО К РАБОТЕ")
        self.status_pill.setObjectName("statusPill")
        top.addWidget(self.status_pill, 0, Qt.AlignmentFlag.AlignVCenter)
        content_layout.addLayout(top)

        self.pages = QStackedWidget()
        self.library_page = self._build_library_page()
        self.settings_page = self._build_settings_page()
        self.pages.addWidget(self.library_page)
        self.pages.addWidget(self.settings_page)
        content_layout.addWidget(self.pages, 1)

        outer.addWidget(sidebar)
        outer.addWidget(content, 1)
        self.setCentralWidget(root)

        self.nav_library.clicked.connect(lambda: self._switch_page(0))
        self.nav_settings.clicked.connect(lambda: self._switch_page(1))

    def _build_library_page(self):
        page = QWidget()
        layout = QVBoxLayout(page)
        layout.setContentsMargins(0, 0, 0, 0)
        layout.setSpacing(16)

        hero = QFrame()
        hero.setObjectName("hero")
        hero_layout = QHBoxLayout(hero)
        hero_layout.setContentsMargins(24, 20, 24, 20)
        hero_text = QVBoxLayout()
        hero_title = QLabel("Создай свой плейлист")
        hero_title.setObjectName("heroTitle")
        hero_desc = QLabel("Добавляй фотографии и видео — собери собственную коллекцию обоев.")
        hero_desc.setObjectName("heroDesc")
        hero_desc.setWordWrap(True)
        hero_text.addWidget(hero_title)
        hero_text.addWidget(hero_desc)
        hero_layout.addLayout(hero_text, 1)
        add_files = NeonButton("+  Добавить файлы", True)
        add_folder = NeonButton("Добавить папку")
        add_files.clicked.connect(self._add_files)
        add_folder.clicked.connect(self._add_folder)
        buttons = QVBoxLayout()
        buttons.addWidget(add_files)
        buttons.addWidget(add_folder)
        hero_layout.addLayout(buttons)
        layout.addWidget(hero)

        row = QHBoxLayout()
        section_title = QLabel("МОЯ МЕДИАТЕКА")
        section_title.setObjectName("sectionTitle")
        self.count_label = QLabel("0 элементов")
        self.count_label.setObjectName("muted")
        row.addWidget(section_title)
        row.addStretch()
        row.addWidget(self.count_label)
        layout.addLayout(row)

        self.table = QTableWidget(0, 3)
        self.table.setObjectName("mediaTable")
        self.table.setHorizontalHeaderLabels(["НАЗВАНИЕ", "ТИП", "РАСПОЛОЖЕНИЕ"])
        self.table.horizontalHeader().setSectionResizeMode(0, QHeaderView.ResizeMode.Stretch)
        self.table.horizontalHeader().setSectionResizeMode(1, QHeaderView.ResizeMode.ResizeToContents)
        self.table.horizontalHeader().setSectionResizeMode(2, QHeaderView.ResizeMode.Stretch)
        self.table.verticalHeader().setVisible(False)
        self.table.setSelectionBehavior(QAbstractItemView.SelectionBehavior.SelectRows)
        self.table.setSelectionMode(QAbstractItemView.SelectionMode.ExtendedSelection)
        self.table.setEditTriggers(QAbstractItemView.EditTrigger.NoEditTriggers)
        self.table.setShowGrid(False)
        self.table.doubleClicked.connect(self._open_selected)
        layout.addWidget(self.table, 1)

        bottom = QHBoxLayout()
        remove_btn = NeonButton("Удалить выбранное")
        clear_btn = NeonButton("Очистить список")
        remove_btn.clicked.connect(self._remove_selected)
        clear_btn.clicked.connect(self._clear_playlist)
        bottom.addWidget(remove_btn)
        bottom.addWidget(clear_btn)
        bottom.addStretch()
        self.play_button = NeonButton("▶  Применить обои", True)
        self.pause_button = NeonButton("Ⅱ  Пауза")
        self.stop_button = NeonButton("■  Остановить")
        self.play_button.clicked.connect(self._start_wallpaper)
        self.pause_button.clicked.connect(self._toggle_pause)
        self.stop_button.clicked.connect(self._stop_wallpaper)
        bottom.addWidget(self.play_button)
        bottom.addWidget(self.pause_btn := self.pause_button)
        bottom.addWidget(self.stop_button)
        layout.addLayout(bottom)

        note = QLabel("Сейчас доступен интерфейс управления медиатекой. Подключение к рабочему столу Windows будет добавлено следующим этапом.")
        note.setObjectName("notice")
        note.setWordWrap(True)
        layout.addWidget(note)
        return page

    def _build_settings_page(self):
        page = QWidget()
        layout = QVBoxLayout(page)
        layout.setContentsMargins(0, 0, 0, 0)
        layout.setSpacing(16)

        title = QLabel("Настройки обоев")
        title.setObjectName("pageTitle")
        desc = QLabel("Настрой параметры будущего воспроизведения.")
        desc.setObjectName("muted")
        layout.addWidget(title)
        layout.addWidget(desc)

        card = QFrame()
        card.setObjectName("settingsCard")
        form = QVBoxLayout(card)
        form.setContentsMargins(24, 22, 24, 22)
        form.setSpacing(18)

        self.mode_combo = QComboBox()
        self.mode_combo.addItems(["Смешанный плейлист", "Только фотографии", "Только видео"])
        self.interval_spin = QSpinBox()
        self.interval_spin.setRange(5, 3600)
        self.interval_spin.setValue(30)
        self.interval_spin.setSuffix(" сек.")
        self.shuffle_check = QCheckBox("Случайный порядок элементов")
        self.mute_check = QCheckBox("Отключить звук у видео")
        self.mute_check.setChecked(True)

        form.addWidget(self._field("Режим плейлиста", self.mode_combo))
        form.addWidget(self._field("Интервал смены фотографий", self.interval_spin))
        form.addWidget(self.shuffle_check)
        form.addWidget(self.mute_check)
        save = NeonButton("Сохранить настройки", True)
        save.clicked.connect(self._save_playlist)
        form.addWidget(save, 0, Qt.AlignmentFlag.AlignLeft)
        layout.addWidget(card)
        layout.addStretch()
        return page

    def _field(self, label: str, widget: QWidget):
        box = QVBoxLayout()
        caption = QLabel(label)
        caption.setObjectName("fieldLabel")
        box.addWidget(caption)
        box.addWidget(widget)
        wrapper = QWidget()
        wrapper.setLayout(box)
        return wrapper

    def _switch_page(self, index: int):
        self.pages.setCurrentIndex(index)
        self.nav_library.setObjectName("navActive" if index == 0 else "navButton")
        self.nav_settings.setObjectName("navActive" if index == 1 else "navButton")
        self.nav_library.style().unpolish(self.nav_library)
        self.nav_library.style().polish(self.nav_library)
        self.nav_settings.style().unpolish(self.nav_settings)
        self.nav_settings.style().polish(self.nav_settings)

    def _add_paths(self, paths):
        known = {item["path"].casefold() for item in self.media}
        added = 0
        for raw in paths:
            path = Path(raw)
            if path.is_file() and path.suffix.lower() in SUPPORTED_EXTENSIONS:
                key = str(path.resolve())
                if key.casefold() not in known:
                    kind = "ФОТО" if path.suffix.lower() in IMAGE_EXTENSIONS else "ВИДЕО"
                    self.media.append({"path": key, "name": path.name, "kind": kind})
                    known.add(key.casefold())
                    added += 1
        self._refresh_table()
        self._save_playlist()
        self.status_pill.setText(f"●  ДОБАВЛЕНО: {added}" if added else "●  НЕТ НОВЫХ ФАЙЛОВ")

    def _add_files(self):
        paths, _ = QFileDialog.getOpenFileNames(
            self, "Добавить медиафайлы", "",
            "Медиафайлы (*.png *.jpg *.jpeg *.bmp *.webp *.gif *.mp4 *.mkv *.mov *.webm *.avi *.wmv *.m4v)"
        )
        if paths:
            self._add_paths(paths)

    def _add_folder(self):
        folder = QFileDialog.getExistingDirectory(self, "Выбрать папку с медиа")
        if folder:
            paths = [str(p) for p in Path(folder).rglob("*") if p.is_file()]
            self._add_paths(paths)

    def _refresh_table(self):
        self.table.setRowCount(len(self.media))
        for row, item in enumerate(self.media):
            name = QTableWidgetItem(("▧  " if item["kind"] == "ФОТО" else "▶  ") + item["name"])
            kind = QTableWidgetItem(item["kind"])
            path = QTableWidgetItem(item["path"])
            name.setToolTip(item["path"])
            path.setToolTip(item["path"])
            self.table.setItem(row, 0, name)
            self.table.setItem(row, 1, kind)
            self.table.setItem(row, 2, path)
        self.count_label.setText(f"{len(self.media)} элементов")

    def _selected_rows(self):
        return sorted({index.row() for index in self.table.selectionModel().selectedRows()}, reverse=True)

    def _remove_selected(self):
        for row in self._selected_rows():
            del self.media[row]
        self._refresh_table()
        self._save_playlist()

    def _clear_playlist(self):
        if not self.media:
            return
        answer = QMessageBox.question(self, "Очистить медиатеку", "Удалить все элементы из списка?")
        if answer == QMessageBox.StandardButton.Yes:
            self.media.clear()
            self._refresh_table()
            self._save_playlist()

    def _open_selected(self):
        rows = self._selected_rows()
        if rows:
            QDesktopServices.openUrl(QUrl.fromLocalFile(self.media[rows[0]]["path"]))

    def _start_wallpaper(self):
        if not self.media:
            QMessageBox.information(self, "Медиатека пуста", "Сначала добавь фотографии или видео.")
            return
        QMessageBox.information(
            self, "Следующий этап разработки",
            "Медиатека готова. Реальное размещение фото и видео за значками рабочего стола Windows будет подключено в следующей версии."
        )

    def _toggle_pause(self):
        if not self.is_running:
            self.status_pill.setText("●  СНАЧАЛА ПРИМЕНИ ОБОИ")
            return
        self.is_paused = not self.is_paused
        self.pause_button.setText("▶  Продолжить" if self.is_paused else "Ⅱ  Пауза")
        self.status_pill.setText("●  ПАУЗА" if self.is_paused else "●  ВОСПРОИЗВЕДЕНИЕ")

    def _stop_wallpaper(self):
        self.is_running = False
        self.is_paused = False
        self.pause_button.setText("Ⅱ  Пауза")
        self.status_pill.setText("●  ОСТАНОВЛЕНО")

    def _save_playlist(self):
        data = {
            "media": self.media,
            "mode": self.mode_combo.currentIndex() if hasattr(self, "mode_combo") else 0,
            "interval": self.interval_spin.value() if hasattr(self, "interval_spin") else 30,
            "shuffle": self.shuffle_check.isChecked() if hasattr(self, "shuffle_check") else False,
            "mute": self.mute_check.isChecked() if hasattr(self, "mute_check") else True,
        }
        try:
            app_data_file().write_text(json.dumps(data, ensure_ascii=False, indent=2), encoding="utf-8")
        except OSError as exc:
            self.status_pill.setText("●  ОШИБКА СОХРАНЕНИЯ")
            QMessageBox.warning(self, "Ошибка", f"Не удалось сохранить список: {exc}")

    def _load_playlist(self):
        file = app_data_file()
        if not file.exists():
            return
        try:
            data = json.loads(file.read_text(encoding="utf-8"))
            for item in data.get("media", []):
                if Path(item.get("path", "")).is_file():
                    self.media.append(item)
            if hasattr(self, "mode_combo"):
                self.mode_combo.setCurrentIndex(max(0, min(2, int(data.get("mode", 0)))))
                self.interval_spin.setValue(max(5, min(3600, int(data.get("interval", 30)))))
                self.shuffle_check.setChecked(bool(data.get("shuffle", False)))
                self.mute_check.setChecked(bool(data.get("mute", True)))
        except (OSError, ValueError, TypeError):
            self.status_pill.setText("●  НЕ УДАЛОСЬ ПРОЧИТАТЬ СПИСОК")


STYLESHEET = """
QWidget { color: #e9edff; font-family: 'Segoe UI'; font-size: 13px; }
#root, #content { background: #0b0d17; }
#sidebar { background: #101321; border-right: 1px solid #222740; }
#brand { color: #f5f7ff; font-size: 25px; font-weight: 800; letter-spacing: 2px; }
#brandSub { color: #7781a7; font-size: 9px; letter-spacing: 3px; }
#muted { color: #7f89a9; font-size: 11px; }
#eyebrow { color: #8e7cff; font-size: 10px; font-weight: 700; letter-spacing: 2px; }
#heading { color: #f4f5ff; font-size: 25px; font-weight: 700; }
#statusPill { background: #142b2b; color: #66e6bd; border: 1px solid #20534b; border-radius: 12px; padding: 8px 12px; font-size: 10px; font-weight: 700; }
#hero { background: qlineargradient(x1:0,y1:0,x2:1,y2:1,stop:0 #191d38,stop:1 #202044); border: 1px solid #34365f; border-radius: 16px; }
#heroTitle { font-size: 19px; font-weight: 700; color: #ffffff; }
#heroDesc { color: #aab1d1; font-size: 12px; }
#sectionTitle { color: #9da7ca; font-size: 10px; font-weight: 700; letter-spacing: 2px; }
#pageTitle { font-size: 24px; font-weight: 700; }
#settingsCard { background: #121626; border: 1px solid #272e49; border-radius: 14px; }
#fieldLabel { color: #aeb8d8; font-size: 12px; font-weight: 600; }
QPushButton { background: #1a2033; color: #dce2ff; border: 1px solid #303956; border-radius: 9px; padding: 10px 14px; font-weight: 600; }
QPushButton:hover { background: #252e4a; border-color: #7567ed; }
QPushButton[primary="true"] { background: #7162ef; border: 1px solid #897cff; color: white; }
QPushButton[primary="true"]:hover { background: #8174ff; }
#navButton, #navActive { text-align: left; padding: 12px; border: 0; background: transparent; color: #929bb9; }
#navButton:hover { background: #1b2034; color: white; }
#navActive { background: #252343; color: #b7adff; border-left: 3px solid #8a7cff; }
QTableWidget { background: #101523; border: 1px solid #252d45; border-radius: 10px; alternate-background-color: #131a2b; selection-background-color: #34305f; selection-color: white; }
QHeaderView::section { background: #151c2d; color: #7f8aab; border: 0; border-bottom: 1px solid #29314b; padding: 11px; font-size: 10px; font-weight: 700; }
QTableWidget::item { padding: 9px; border-bottom: 1px solid #1e263a; }
QComboBox, QSpinBox { background: #0e1422; border: 1px solid #303956; border-radius: 8px; padding: 9px; min-height: 20px; }
QComboBox QAbstractItemView { background: #151c2d; selection-background-color: #5146a8; }
QCheckBox { spacing: 10px; color: #d8def6; padding: 5px 0; }
QCheckBox::indicator { width: 17px; height: 17px; }
QCheckBox::indicator:unchecked { background: #0e1422; border: 1px solid #46506e; border-radius: 4px; }
QCheckBox::indicator:checked { background: #7768f4; border: 1px solid #9a8fff; border-radius: 4px; }
#notice { color: #7783a5; background: #111827; border: 1px solid #28314b; border-radius: 8px; padding: 10px; font-size: 11px; }
"""

def main():
    app = QApplication(sys.argv)
    app.setApplicationName(APP_NAME)
    app.setStyle("Fusion")
    app.setStyleSheet(STYLESHEET)
    window = MainWindow()
    window.show()
    sys.exit(app.exec())


if __name__ == "__main__":
    main()
