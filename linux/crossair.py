#!/usr/bin/env python3
"""crossAir editor and overlay for X11."""
import base64
import json
import os
from pathlib import Path
import sys
import time

DEFAULT = [12, 4, 2, 2, -12386366, 1, 48, 100, 0, 0, 0, -1, -1, -1, -1, 0, 100, 0, 0]
LIMITS = [(0,40),(0,24),(1,12),(0,16),(-2147483648,2147483647),(0,1),(4,160),
          (0,100),(0,360),(0,16),(0,3),*((-1,40),)*4,(0,1),(10,400),(-8192,8192),(-8192,8192)]
MAX_IMAGE = 16 * 1024 * 1024

def decode(code):
    version, fields, ext, encoded = code.strip().split(":")
    values = list(map(int, fields.split(",")))
    if version != "CA1" or len(values) not in (7, 10, 19) or ext not in ("", ".png", ".gif"):
        raise ValueError("Invalid crossAir share code.")
    values += DEFAULT[len(values):]
    if any(not low <= value <= high for value, (low, high) in zip(values, LIMITS)):
        raise ValueError("A design value is out of range.")
    if len(encoded) > ((MAX_IMAGE + 2) // 3) * 4:
        raise ValueError("Image exceeds 16 MB.")
    data = base64.b64decode(encoded, validate=True)
    if len(data) > MAX_IMAGE or bool(data) != bool(ext):
        raise ValueError("Invalid image payload.")
    return values, ext, data

def encode(values, ext, data):
    return "CA1:" + ",".join(map(str, values)) + ":" + ext + ":" + base64.b64encode(data).decode("ascii")

if "--test" in sys.argv:
    assert decode(encode(DEFAULT, "", b"")) == (DEFAULT, "", b"")
    assert decode(encode(DEFAULT[:7], "", b""))[0] == DEFAULT
    assert decode(encode(DEFAULT, ".gif", b"GIF89a"))[2] == b"GIF89a"
    try:
        decode("CA1:1,2:.png:!")
    except ValueError:
        pass
    else:
        raise AssertionError("Invalid input was accepted")
    raise SystemExit(0)

from PyQt5 import QtCore as C, QtGui as G, QtWidgets as W
from PyQt5.QtCore import Qt

class Preview(W.QWidget):
    def __init__(self, studio, overlay=False):
        super().__init__()
        self.studio = studio
        self.overlay = overlay
        if overlay:
            self.setWindowFlags(Qt.Tool | Qt.FramelessWindowHint | Qt.WindowStaysOnTopHint |
                                Qt.WindowTransparentForInput | Qt.WindowDoesNotAcceptFocus)
            self.setAttribute(Qt.WA_TranslucentBackground)
            self.setAttribute(Qt.WA_ShowWithoutActivating)
            self.resize(272, 272)
        else:
            self.setMinimumSize(320, 280)

    def paintEvent(self, event):
        painter = G.QPainter(self)
        if not self.overlay:
            painter.fillRect(self.rect(), G.QColor("#141923"))
            painter.setPen(G.QColor("#303849"))
            for x in range(self.width() // 2 % 24, self.width(), 24):
                painter.drawLine(x, 0, x, self.height())
            for y in range(self.height() // 2 % 24, self.height(), 24):
                painter.drawLine(0, y, self.width(), y)
        painter.translate(self.width() // 2, self.height() // 2)
        painter.setRenderHint(G.QPainter.Antialiasing)
        self.studio.draw(painter)

class Studio(W.QWidget):
    def __init__(self):
        super().__init__()
        self.setWindowTitle("crossAir for Linux")
        self.resize(810, 690)
        self.values = DEFAULT.copy()
        self.ext, self.data, self.image = "", b"", G.QImage()
        self.movie = None
        self.buffer = None
        self.syncing = False
        self.overlay = Preview(self, True)
        self.directory = Path(os.environ.get("XDG_DATA_HOME", str(Path.home() / ".local/share"))) / "crossair"
        self.directory.mkdir(parents=True, exist_ok=True)
        self.store = self.directory / "designs.json"
        self.saved = {"Library": {}, "Profiles": {}}
        startup_error = ""
        try:
            if self.store.exists():
                self.saved.update(json.loads(self.store.read_text(encoding="utf-8")))
        except (OSError, ValueError) as error:
            startup_error = str(error)

        root = W.QVBoxLayout(self)
        top = W.QHBoxLayout()
        root.addLayout(top)
        self.screen = W.QComboBox()
        self.screen.addItems([s.name() for s in W.QApplication.screens()])
        self.screen.currentIndexChanged.connect(self.place_overlay)
        top.addWidget(W.QLabel("Overlay display"))
        top.addWidget(self.screen)
        self.toggle = W.QPushButton("Show overlay")
        self.toggle.clicked.connect(self.toggle_overlay)
        top.addWidget(self.toggle)
        tabs = W.QTabWidget()
        root.addWidget(tabs)
        editor = W.QWidget()
        tabs.addTab(editor, "Customize")
        edit = W.QHBoxLayout(editor)
        left = W.QVBoxLayout()
        edit.addLayout(left, 1)
        self.preview = Preview(self)
        left.addWidget(self.preview)
        for label, action in (
            ("Import PNG / GIF", self.import_image), ("Try Mint Pulse", self.sample),
            ("Use drawn crosshair", self.clear_image), ("Import share code", self.import_code),
            ("Copy share code", self.copy_code), ("Reset design", self.reset_design),
        ):
            button = W.QPushButton(label)
            button.clicked.connect(action)
            left.addWidget(button)
        fields = W.QFormLayout()
        edit.addLayout(fields)
        self.fields = {}
        names = {0:"Arm length",1:"Gap",2:"Thickness",3:"Center dot",5:"Black outline",
                 6:"Image size",7:"Opacity (%)",8:"Rotation",9:"Glow",11:"Left arm",
                 12:"Right arm",13:"Top arm",14:"Bottom arm",15:"Rainbow",
                 16:"GIF speed (%)",17:"X offset",18:"Y offset"}
        for index in range(19):
            if index == 4:
                button = W.QPushButton("Pick color")
                button.clicked.connect(self.pick_color)
                fields.addRow("Color", button)
                self.color_button = button
            elif index == 10:
                combo = W.QComboBox()
                combo.addItems(["Cross", "Circle", "Square", "T shape"])
                combo.currentIndexChanged.connect(lambda value: self.change(10, value))
                fields.addRow("Shape", combo)
                self.fields[index] = combo
            else:
                number = W.QSpinBox()
                number.setRange(*LIMITS[index])
                number.valueChanged.connect(lambda value, i=index: self.change(i, value))
                title = names[index] + (" (-1 inherits)" if 11 <= index <= 14 else "")
                fields.addRow(title, number)
                self.fields[index] = number
        self.lists = {}
        for group in ("Library", "Profiles"):
            pane = W.QWidget()
            tabs.addTab(pane, group)
            layout = W.QVBoxLayout(pane)
            listing = W.QListWidget()
            self.lists[group] = listing
            layout.addWidget(listing)
            buttons = W.QHBoxLayout()
            layout.addLayout(buttons)
            for label, action in (("Save current design", self.save), ("Load", self.load), ("Delete", self.delete)):
                button = W.QPushButton(label)
                button.clicked.connect(lambda checked, g=group, fn=action: self.guard(fn, g))
                buttons.addWidget(button)
            self.refresh(group)
        self.timer = C.QTimer(self)
        self.timer.timeout.connect(self.repaint_views)
        self.timer.start(33)
        self.sync()
        if startup_error:
            W.QMessageBox.warning(self, "crossAir", startup_error)

    def guard(self, action, *args):
        try:
            action(*args)
        except (OSError, ValueError, RuntimeError) as error:
            W.QMessageBox.warning(self, "crossAir", str(error))

    def redraw(self):
        self.place_overlay()
        self.repaint_views()

    def repaint_views(self):
        self.preview.update()
        if self.overlay.isVisible():
            self.overlay.update()

    def place_overlay(self):
        screens = W.QApplication.screens()
        index = max(0, min(self.screen.currentIndex(), len(screens) - 1))
        center = screens[index].geometry().center()
        self.overlay.move(center.x() - 135 + self.values[17], center.y() - 135 + self.values[18])

    def toggle_overlay(self):
        if self.overlay.isVisible():
            self.overlay.hide()
            self.toggle.setText("Show overlay")
        else:
            self.place_overlay()
            self.overlay.show()
            self.toggle.setText("Hide overlay")

    def change(self, index, value):
        if not self.syncing:
            self.values[index] = value
            if index == 16 and self.movie:
                self.movie.setSpeed(value)
            self.redraw()

    def sync(self):
        self.syncing = True
        try:
            for index, field in self.fields.items():
                if isinstance(field, W.QComboBox):
                    field.setCurrentIndex(self.values[index])
                else:
                    field.setValue(self.values[index])
            self.color_button.setText(self.color().name().upper())
        finally:
            self.syncing = False
        if self.movie:
            self.movie.setSpeed(self.values[16])
        self.redraw()

    def color(self):
        return G.QColor.fromRgb(self.values[4] & 0xFFFFFF)

    def pick_color(self):
        color = W.QColorDialog.getColor(self.color(), self)
        if color.isValid():
            self.values[4] = color.rgb() - 2**32
            self.sync()

    def draw(self, painter):
        length, gap, width, dot, _, outline, size, opacity, rotation, glow, shape = self.values[:11]
        painter.setOpacity(opacity / 100)
        painter.rotate(rotation)
        color = self.color()
        if self.values[15]:
            color = G.QColor.fromHsv(int(time.monotonic() * 90) % 360, 240, 255)
        if not self.image.isNull():
            image = self.image.scaled(size, size, Qt.KeepAspectRatio, Qt.SmoothTransformation)
            painter.drawImage(-(image.width() // 2), -(image.height() // 2), image)
            return
        arms = [length if v == -1 else v for v in self.values[11:15]]
        segments = [(-gap-arms[0],0,-gap,0), (gap,0,gap+arms[1],0),
                    (0,-gap-arms[2],0,-gap), (0,gap,0,gap+arms[3])]
        def stroke(ink, thickness):
            painter.setPen(G.QPen(ink, thickness, Qt.SolidLine, Qt.FlatCap))
            radius = max(1, length + gap)
            if shape == 1:
                painter.drawEllipse(C.QPoint(0, 0), radius, radius)
            elif shape == 2:
                painter.drawRect(-radius, -radius, radius * 2, radius * 2)
            else:
                for i, segment in enumerate(segments):
                    if arms[i] and not (shape == 3 and i == 2):
                        painter.drawLine(*segment)
            if dot:
                painter.fillRect(-thickness // 2 - dot // 2, -thickness // 2 - dot // 2,
                                 dot + thickness, dot + thickness, ink)
        for step in range(glow, 0, -1):
            halo = G.QColor(color)
            halo.setAlpha(13)
            stroke(halo, width + step * 2)
        if outline:
            stroke(G.QColor("black"), width + 2)
        stroke(color, width)

    def set_image(self, ext, data):
        image = G.QImage()
        movie = buffer = None
        if data:
            buffer = C.QBuffer()
            buffer.setData(data)
            buffer.open(C.QIODevice.ReadOnly)
            reader = G.QImageReader(buffer, ext[1:].encode())
            bounds = reader.size()
            if not bounds.isValid() or max(bounds.width(), bounds.height()) > 4096:
                raise ValueError("Choose a valid PNG or GIF up to 4096 pixels per side.")
            image = reader.read()
            if image.isNull():
                raise ValueError("The PNG or GIF could not be decoded.")
            if ext == ".gif":
                buffer.seek(0)
                movie = G.QMovie(buffer, b"gif")
                movie.setSpeed(self.values[16])
                movie.frameChanged.connect(self.frame_changed)
        if self.movie:
            self.movie.stop()
        self.movie, self.buffer = movie, buffer
        self.ext, self.data, self.image = ext, data, image
        if movie:
            movie.start()
        self.repaint_views()

    def frame_changed(self):
        if self.movie:
            self.image = self.movie.currentImage()
            self.repaint_views()

    def open_image(self, filename):
        file = Path(filename)
        if file.suffix.lower() not in (".png", ".gif") or file.stat().st_size > MAX_IMAGE:
            raise ValueError("Choose a PNG or GIF up to 16 MB.")
        self.set_image(file.suffix.lower(), file.read_bytes())

    def import_image(self):
        name, _ = W.QFileDialog.getOpenFileName(self, "Import crosshair", "", "Images (*.png *.gif)")
        if name:
            self.guard(self.open_image, name)

    def sample(self):
        local = Path(__file__).with_name("MintPulse.gif")
        if not local.exists():
            local = Path(__file__).resolve().parents[1] / "crossAir" / "MintPulse.gif"
        if not local.exists():
            local = Path(__file__).resolve().parents[1] / "MintPulse.gif"
        self.guard(self.open_image, local)

    def clear_image(self):
        self.set_image("", b"")

    def reset_design(self):
        self.values = DEFAULT.copy()
        self.clear_image()
        self.sync()

    def copy_code(self):
        W.QApplication.clipboard().setText(encode(self.values, self.ext, self.data))

    def apply_code(self, code):
        values, ext, data = decode(code)
        self.set_image(ext, data)
        self.values = values
        self.sync()

    def import_code(self):
        code, ok = W.QInputDialog.getMultiLineText(self, "Share code", "Paste a crossAir share code")
        if ok:
            self.guard(self.apply_code, code)

    def refresh(self, group):
        self.lists[group].clear()
        self.lists[group].addItems(sorted(self.saved[group], key=str.casefold))

    def persist(self):
        temporary = self.store.with_suffix(".tmp")
        temporary.write_text(json.dumps(self.saved, ensure_ascii=False), encoding="utf-8")
        temporary.replace(self.store)

    def save(self, group):
        name, ok = W.QInputDialog.getText(self, "Save design", "Name")
        name = name.strip()
        if not ok or not name:
            return
        if name in self.saved[group] and W.QMessageBox.question(self, "Replace design?", name) != W.QMessageBox.Yes:
            return
        self.saved[group][name] = encode(self.values, self.ext, self.data)
        self.persist()
        self.refresh(group)

    def load(self, group):
        item = self.lists[group].currentItem()
        if item:
            self.apply_code(self.saved[group][item.text()])

    def delete(self, group):
        item = self.lists[group].currentItem()
        if item and W.QMessageBox.question(self, "Delete design?", item.text()) == W.QMessageBox.Yes:
            del self.saved[group][item.text()]
            self.persist()
            self.refresh(group)

    def closeEvent(self, event):
        self.overlay.close()
        super().closeEvent(event)

def main():
    if os.environ.get("XDG_SESSION_TYPE", "").lower() == "wayland" or not os.environ.get("DISPLAY"):
        raise SystemExit("crossAir currently requires an X11 desktop session.")
    app = W.QApplication([sys.argv[0], "-platform", "xcb"])
    app.setStyle("Fusion")
    studio = Studio()
    studio.show()
    return app.exec_()

if __name__ == "__main__":
    raise SystemExit(main())

