"""UI-only fixtures: two simulated phones, a real encoded H.264 keyframe.

This does not test iPhone hardware or XCTest. Runs the built Rust HTTP server,
intercepts only this test browser's device/WS traffic, and checks real UI input.
Usage: python tests/ui_smoke.py --exe path/to/H2RealtimeLab.exe
Requires Playwright Chromium, PyAV, numpy in the test environment only.
"""
import argparse
import json
from pathlib import Path
import queue
import struct
import subprocess
import threading
from fractions import Fraction

import av
import numpy as np
from playwright.sync_api import sync_playwright, expect


def encoded_frame():
    encoder = av.CodecContext.create('libx264', 'w')
    encoder.width, encoder.height = 270, 480
    encoder.pix_fmt = 'yuv420p'
    encoder.time_base, encoder.framerate = Fraction(1, 30), Fraction(30, 1)
    encoder.options = {'tune': 'zerolatency', 'preset': 'ultrafast', 'profile': 'baseline'}
    pixels = np.zeros((480, 270, 3), dtype=np.uint8)
    pixels[:] = [225, 237, 255]
    pixels[120:360, 50:220] = [40, 110, 230]
    frame = av.VideoFrame.from_ndarray(pixels, format='rgb24')
    frame.pts = 0
    packets = encoder.encode(frame) + encoder.encode(None)
    data = b''.join(bytes(packet) for packet in packets)
    assert b'\x00\x00\x00\x01' in data
    return struct.pack('>BBBBIIQ', 1, 1, 0, 0, 270, 480, 1000) + data


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--exe', type=Path, required=True)
    args = parser.parse_args()
    output = Path(__file__).resolve().parents[1] / 'dist' / 'qa'
    output.mkdir(parents=True, exist_ok=True)
    process = subprocess.Popen([str(args.exe.resolve()), '--headless', '--no-discovery'], stdout=subprocess.PIPE,
                               stderr=subprocess.STDOUT, text=True, encoding='utf-8', errors='replace')
    lines = queue.Queue()
    threading.Thread(target=lambda: [lines.put(line.strip()) for line in process.stdout], daemon=True).start()
    try:
        for _ in range(40):
            line = lines.get(timeout=10)
            if line.startswith('LAB_URL='):
                url = line.split('=', 1)[1]
                break
        else:
            raise AssertionError('No diagnostic URL')
        packet = encoded_frame()
        commands, errors = [], []
        statuses = [dict(udid=f'QA-SIMULATED-{n}', control=True, video=True,
                        controlMessage='QA fixture · không phải iPhone thật', videoMessage='H.264 test pattern',
                        queueUs=1000, rpcUs=2500, coalesced=2, frames=1, width=270, height=480)
                    for n in (1, 2)]
        with sync_playwright() as p:
            browser = p.chromium.launch()
            page = browser.new_page(viewport={'width': 1280, 'height': 900})
            page.on('pageerror', lambda e: errors.append(str(e)))
            page.route('**/api/devices', lambda route: route.fulfill(json={'devices': statuses, 'error': ''}))

            def socket(route):
                if '/control?' in route.url:
                    route.on_message(lambda message: commands.append(json.loads(message)))
                else:
                    route.on_message(lambda message: route.send(packet) if message == 'keyframe' else None)

            page.route_web_socket('**/control?*', socket)
            page.route_web_socket('**/video/*', socket)
            page.goto(url)
            page.locator('.phone').nth(1).wait_for()
            expect(page.locator('.phone .placeholder[hidden]')).to_have_count(2, timeout=15000)
            page.get_by_text('Chọn máy sẵn sàng', exact=True).click()
            page.locator('#live').check()
            box = page.locator('canvas').first.bounding_box()
            page.mouse.move(box['x'] + box['width'] * .4, box['y'] + box['height'] * .4)
            page.mouse.down()
            page.mouse.move(box['x'] + box['width'] * .6, box['y'] + box['height'] * .6, steps=8)
            page.mouse.up()
            page.wait_for_timeout(100)
            touch = [c for c in commands if c['action'] == 'touch']
            assert touch[0]['touch']['phase'] == 'down'
            assert touch[-1]['touch']['phase'] == 'up'
            assert any(c['touch']['phase'] == 'move' for c in touch)
            assert all(len(c['targets']) == 2 for c in touch)
            assert [c['touch']['sequence'] for c in touch] == list(range(len(touch)))
            assert all(0 <= c['touch']['x'] <= 1 and 0 <= c['touch']['y'] <= 1 for c in touch)
            page.get_by_text('Nhả tất cả', exact=True).click()
            page.wait_for_timeout(50)
            assert commands[-1]['action'] == 'cancel'
            for width in (1280, 768, 375, 320):
                page.set_viewport_size({'width': width, 'height': 900})
                page.screenshot(path=str(output / f'ui-{width}.png'), full_page=True)
                assert page.evaluate('document.documentElement.scrollWidth <= innerWidth'), width
            assert not errors, errors
            browser.close()
        print('PASS: H.264 decode, two-phone selection, immediate DOWN/MOVE/UP, cancel, 4 viewport widths')
        print(f'QA screenshots (simulated phones): {output}')
    finally:
        process.terminate()
        try:
            process.wait(timeout=5)
        except subprocess.TimeoutExpired:
            process.kill(); process.wait(timeout=5)


if __name__ == '__main__':
    main()
