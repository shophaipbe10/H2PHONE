"""Single-device feasibility GUI. No USB access until the user clicks a button."""
import datetime
import http.client
import json
from pathlib import Path
import queue
import subprocess
import threading
import time
import tkinter as tk
from tkinter import ttk
import uuid

ROOT = Path(__file__).resolve().parent


class ProbeUI:
    def __init__(self):
        self.root = tk.Tk()
        self.root.title("H2 · XCTest Event Probe · Một iPhone")
        self.root.geometry("660x780")
        self.root.minsize(400, 520)
        self.host = None
        self.port = None
        self.gesture = None
        self.sequence = -1
        self.point = [0.5, 0.6]
        self.dirty = False
        self.last_send = 0
        self.jobs = queue.Queue(maxsize=64)
        self.events = queue.Queue()
        self.connected = False
        self.locked = False
        self.closing = False
        self.phones = []
        (ROOT / "dist").mkdir(exist_ok=True)
        self.log = ROOT / "dist" / (datetime.datetime.now().strftime("gui-%Y%m%d-%H%M%S-") + uuid.uuid4().hex[:6] + ".jsonl")
        main = ttk.Frame(self.root, padding=14); main.pack(fill="both", expand=True)
        ttk.Label(main, text="XCTest Event Synthesis — kiểm chứng contact thật", wraplength=560).pack(anchor="w")
        ttk.Label(main, text="Cài cả app + runner, mở khóa iPhone và đóng phần mềm HID/video cũ.", wraplength=560).pack(anchor="w", pady=(4, 12))
        row = ttk.Frame(main); row.pack(fill="x")
        self.device = ttk.Combobox(row, state="readonly"); self.device.pack(side="left", fill="x", expand=True)
        self.find_button = ttk.Button(row, text="Tìm iPhone", command=self.find); self.find_button.pack(side="left", padx=6)
        self.connect_button = ttk.Button(row, text="Kết nối", command=self.connect); self.connect_button.pack(side="left")
        self.status = tk.StringVar(value="Chưa kết nối. Bấm Tìm iPhone.")
        ttk.Label(main, textvariable=self.status, wraplength=570).pack(fill="x", pady=10)
        actions = ttk.Frame(main); actions.pack(fill="x")
        self.buttons = []
        for text, method in [("1. Mở app test", "prepare"), ("2. Xóa số đếm", "reset"), ("3. Mẫu chuẩn", "baseline"), ("Đọc contact", "observe")]:
            button = ttk.Button(actions, text=text, command=lambda m=method: self.command(m), state="disabled")
            button.pack(side="left", padx=(0, 4)); self.buttons.append(button)
        self.mode = tk.StringVar(value="fresh-suffix")
        self.mode_box = ttk.Combobox(main, textvariable=self.mode, values=["fresh-suffix", "retained-suffix"], state="readonly")
        self.mode_box.pack(anchor="w", pady=8)
        self.counts = tk.StringVar(value="Touch thật: chưa có dữ liệu")
        ttk.Label(main, textvariable=self.counts, wraplength=570).pack(anchor="w", pady=4)
        ttk.Label(main, text="Kéo trong vùng dưới, đảo hướng khi còn giữ chuột. Đây là bảng tọa độ, không phải hình chiếu iPhone.", wraplength=570).pack(anchor="w")
        self.canvas = tk.Canvas(main, background="#eef6ff", highlightbackground="#aad6ff", highlightthickness=1)
        self.canvas.pack(fill="both", expand=True, pady=8)
        self.canvas.bind("<ButtonPress-1>", self.down)
        self.canvas.bind("<B1-Motion>", self.move)
        self.canvas.bind("<ButtonRelease-1>", self.up)
        self.canvas.bind("<Escape>", lambda _: self.release())
        self.root.bind("<FocusOut>", self.focus_lost)
        self.root.protocol("WM_DELETE_WINDOW", self.close)
        self.root.after(30, self.poll)
        self.root.after(16, self.tick)
        threading.Thread(target=self.worker, daemon=True).start()

    def executable(self):
        name = (ROOT / "dist/current-host.txt").read_text(encoding="ascii").strip()
        if not name.startswith("H2EventProbeHost-") or Path(name).name != name:
            raise RuntimeError("Invalid host marker; rebuild helper")
        return ROOT / "dist" / name

    def find(self):
        if self.host:
            return
        self.status.set("Đang tìm USB iPhone…")
        def task():
            try:
                result = subprocess.run([str(self.executable()), "--list"], capture_output=True, text=True, encoding="utf-8", timeout=10, creationflags=subprocess.CREATE_NO_WINDOW)
                value = json.loads(result.stdout.strip().splitlines()[-1])
                if result.returncode or "error" in value or value.get("type") == "error":
                    raise RuntimeError(value.get("message", "Cannot list iPhones"))
                self.events.put(("devices", value["devices"]))
            except Exception as error:
                self.events.put(("error", str(error)))
        threading.Thread(target=task, daemon=True).start()

    def connect(self):
        if self.host or not self.device.get():
            return
        self.status.set("Đang khởi động runner và mở USB forwarding…")
        self.connect_button.configure(state="disabled"); self.find_button.configure(state="disabled")
        try:
            self.host = subprocess.Popen([str(self.executable()), self.device.get()], stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True, encoding="utf-8", creationflags=subprocess.CREATE_NO_WINDOW)
        except Exception as error:
            self.events.put(("error", str(error))); return
        host = self.host
        def output():
            for line in host.stdout:
                try:
                    value = json.loads(line)
                    self.events.put((value.get("type", "status"), value))
                except ValueError:
                    pass
            self.events.put(("host_exit", host.wait()))
        def errors():
            with (ROOT / "dist/probe-host.log").open("a", encoding="utf-8") as file:
                for line in host.stderr:
                    file.write(line); file.flush()
        threading.Thread(target=output, daemon=True).start()
        threading.Thread(target=errors, daemon=True).start()

    def enqueue(self, request):
        try:
            self.jobs.put_nowait(request)
        except queue.Full:
            self.fail("Hàng đợi request đầy. Dừng runner, không phát lại gesture.")

    def command(self, method):
        if not self.connected or self.locked or self.gesture:
            return
        self.locked = True
        self.enqueue({"method": method})

    def point_at(self, event):
        return [max(0., min(1., event.x / max(1, self.canvas.winfo_width()))), max(0., min(1., event.y / max(1, self.canvas.winfo_height())))]

    def emit(self, phase):
        self.sequence += 1; self.last_send = time.monotonic()
        self.enqueue({"method": "touch", "phase": phase, "gesture": self.gesture, "sequence": self.sequence, "mode": self.mode.get(), "x": self.point[0], "y": self.point[1]})

    def down(self, event):
        if not self.connected or self.locked or self.gesture:
            return
        self.canvas.focus_set(); self.canvas.grab_set()
        self.gesture = uuid.uuid4().hex; self.sequence = -1
        self.point = self.point_at(event); self.dirty = False
        self.canvas.delete("all"); self.emit("down")

    def move(self, event):
        if not self.gesture:
            return
        old = self.point; self.point = self.point_at(event); self.dirty = True
        w, h = self.canvas.winfo_width(), self.canvas.winfo_height()
        self.canvas.create_line(old[0]*w, old[1]*h, self.point[0]*w, self.point[1]*h, fill="#2563eb", width=3)

    def up(self, event):
        if self.gesture:
            new = self.point_at(event); self.dirty |= new != self.point; self.point = new
            self.release()

    def release(self):
        if not self.gesture:
            return
        if self.dirty:
            self.emit("move")
        self.emit("up"); self.gesture = None; self.dirty = False; self.locked = True
        self.canvas.grab_release()

    def focus_lost(self, _):
        if self.gesture:
            self.root.after(40, lambda: self.release() if self.root.focus_displayof() is None else None)

    def tick(self):
        # One in-flight synthesis request; never pretend pipelining adds live
        # support. Drop intermediate queued MOVE only, preserving DOWN/UP.
        if self.gesture and (self.dirty or time.monotonic()-self.last_send > 0.7) and self.jobs.empty():
            self.emit("move"); self.dirty = False
        if not self.closing:
            self.root.after(16, self.tick)

    def worker(self):
        while True:
            request = self.jobs.get()
            if request is None:
                return
            try:
                connection = http.client.HTTPConnection("127.0.0.1", self.port, timeout=5)
                try:
                    connection.request("POST", "/probe", json.dumps(request), {"Content-Type": "application/json"})
                    response = connection.getresponse(); raw = response.read(1048577)
                    if response.status != 200 or len(raw) > 1048576:
                        raise RuntimeError("Invalid probe response")
                    value = json.loads(raw)
                finally:
                    connection.close()
                with self.log.open("a", encoding="utf-8") as file:
                    file.write(json.dumps({"request": request, "response": value}) + "\n")
                if "error" in value:
                    raise RuntimeError(value["error"])
                self.events.put(("reply", (request, value["result"])))
            except Exception as error:
                while not self.jobs.empty():
                    try: self.jobs.get_nowait()
                    except queue.Empty: break
                self.events.put(("error", str(error)))

    def fail(self, error):
        self.connected = False; self.locked = False
        self.gesture = None; self.dirty = False
        try: self.canvas.grab_release()
        except tk.TclError: pass
        self.status.set(f"Lỗi: {error}\nChưa chứng minh Live Touch. Xem iPhone và đóng/mở lại runner nếu synthesis không chắc chắn.")
        for button in self.buttons: button.configure(state="disabled")

    def poll(self):
        try:
            while True:
                kind, value = self.events.get_nowait()
                if kind == "devices":
                    self.phones = value; self.device["values"] = value
                    if value: self.device.current(0)
                    self.status.set(f"Tìm thấy {len(value)} iPhone. Chọn một máy rồi Kết nối.")
                elif kind == "ready":
                    self.port = value["port"]; self.connected = True
                    self.status.set("Runner sẵn sàng. Bấm Mở app test → Xóa số đếm → Mẫu chuẩn trước khi thử kéo.")
                    for button in self.buttons: button.configure(state="normal")
                elif kind == "status":
                    self.status.set(value.get("message", str(value)))
                elif kind == "error":
                    self.fail(value.get("message", str(value)) if isinstance(value, dict) else value)
                elif kind == "host_exit" and not self.closing:
                    self.fail(f"Runner host đã dừng ({value}).")
                elif kind == "reply":
                    request, reply = value
                    if request["method"] != "touch" or request.get("phase") == "up": self.locked = False
                    observed = reply.get("observed", reply)
                    if "active" in observed:
                        self.counts.set(f"Touch thật: Contact {observed['active']} · DOWN {observed['down']} · MOVE {observed['move']} · UP {observed['up']} · CANCEL {observed['cancel']}")
                    self.status.set("Đã nhận phản hồi. Kiểm tra Contact thật và màn hình iPhone; gửi thành công chưa chứng minh giữ ngón.")
        except queue.Empty:
            pass
        if not self.closing: self.root.after(30, self.poll)

    def close(self):
        if self.closing:
            return
        self.release(); self.closing = True
        host = self.host
        def cleanup():
            # Allow a pending UP attempt before closing the runner host stdin.
            time.sleep(0.5)
            if host and host.stdin:
                try: host.stdin.close()
                except OSError: pass
        threading.Thread(target=cleanup, daemon=True).start()
        self.root.after(650, self.root.destroy)


if __name__ == "__main__":
    ProbeUI().root.mainloop()
