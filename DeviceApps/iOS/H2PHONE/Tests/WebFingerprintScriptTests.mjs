import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import vm from 'node:vm';
import { fileURLToPath } from 'node:url';

const testsDir = path.dirname(fileURLToPath(import.meta.url));
const sourcePath = path.join(testsDir, '..', 'Tweak', 'WebFingerprint.m');
const objectiveC = fs.readFileSync(sourcePath, 'utf8');
const builder = objectiveC.match(/NSString \*source\s*=([\s\S]*?);\s*NSDictionary \*payload/);
assert.ok(builder, 'WebFingerprintScript template must be discoverable');

const literals = [...builder[1].matchAll(/@"((?:\\.|[^"\\])*)"/g)];
assert.ok(literals.length > 0, 'script template must contain Objective-C string literals');
const template = literals.map((match) => JSON.parse(`"${match[1]}"`)).join('');

function buildScript(userAgent, profile, seed, safari = false) {
  const payload = JSON.stringify({ userAgent, profile, safari, seed: seed & 0xff })
    .replaceAll('\u2028', '\\u2028').replaceAll('\u2029', '\\u2029');
  return template.replaceAll('__H2_PAYLOAD__', payload);
}

function contextWithNavigator() {
  function Navigator() {}
  Object.defineProperties(Navigator.prototype, {
    userAgent: { configurable: true, enumerable: true, get: () => 'original' },
    appVersion: { configurable: true, enumerable: true, get: () => 'original' },
    language: { configurable: true, enumerable: true, get: () => 'en-US' },
    languages: { configurable: true, enumerable: true, get: () => ['en-US'] },
    platform: { configurable: true, enumerable: true, get: () => 'original' },
    vendor: { configurable: true, enumerable: true, get: () => 'original' },
    hardwareConcurrency: { configurable: true, enumerable: true, get: () => 2 },
    maxTouchPoints: { configurable: true, enumerable: true, get: () => 1 },
  });
  const navigator = new Navigator();
  function Screen() {}
  Object.defineProperties(Screen.prototype, {
    width: { configurable: true, get: () => 1 }, height: { configurable: true, get: () => 1 },
    availWidth: { configurable: true, get: () => 1 }, availHeight: { configurable: true, get: () => 1 },
    colorDepth: { configurable: true, get: () => 24 }, pixelDepth: { configurable: true, get: () => 24 },
  });
  const screen = new Screen();
  function WebGLRenderingContext() {}
  WebGLRenderingContext.prototype.getParameter = function (parameter) { return `original:${parameter}`; };
  const window = { screen };
  Object.defineProperty(window, 'devicePixelRatio', { configurable: true, get: () => 1 });
  return vm.createContext({ window, Screen, screen, Navigator, navigator, WebGLRenderingContext, Date, Intl });
}

const profile = { screenWidth: 430, screenHeight: 932, screenScale: 3, cores: 6, maxTouchPoints: 5, webglVendor: 'Apple Inc.', webglRenderer: 'Apple GPU' };
const specialUA = `Mozilla/'quote'\\slash\u2028line\u2029end __SEED__ __UA_JSON__ __PROFILE_JSON__ __H2_PAYLOAD__`;
const firstContext = contextWithNavigator();
const nativeOffset = firstContext.Date.prototype.getTimezoneOffset;
const nativeOptions = firstContext.Intl.DateTimeFormat.prototype.resolvedOptions;
vm.runInContext(buildScript(specialUA, profile, 511), firstContext);
assert.equal(firstContext.Date.prototype.getTimezoneOffset, nativeOffset);
assert.equal(firstContext.Intl.DateTimeFormat.prototype.resolvedOptions, nativeOptions);
assert.equal(firstContext.navigator.userAgent, specialUA, 'special-character UA must round-trip');
assert.equal(firstContext.window.__h2phoneFingerprint.seed, 255, 'seed must be masked to one byte');
assert.equal(firstContext.navigator.vendor, 'original', 'navigator vendor must remain WebKit-native');
assert.equal(firstContext.navigator.platform, 'original', 'navigator platform must remain WebKit-native');
assert.equal(firstContext.navigator.language, 'en-US', 'navigator language must remain WebKit-native');
assert.deepEqual([...firstContext.navigator.languages], ['en-US'], 'navigator languages must remain WebKit-native');

const replacementUA = 'replacement/2.0';
vm.runInContext(buildScript(replacementUA, profile, 258), firstContext);
assert.equal(firstContext.navigator.userAgent, replacementUA, 'existing state must update its UA');
assert.equal(firstContext.window.__h2phoneFingerprint.seed, 2, 'existing state must update its seed');
assert.equal(firstContext.screen.width, 430, 'screen width must come from profile');
assert.equal(firstContext.screen.height, 932, 'screen height must come from profile');
assert.equal(firstContext.window.devicePixelRatio, 3, 'DPR must come from profile');
assert.equal(firstContext.navigator.hardwareConcurrency, 6, 'CPU count must come from profile');
assert.equal(firstContext.navigator.maxTouchPoints, 5, 'touch count must come from profile');
const gl = new firstContext.WebGLRenderingContext();
assert.equal(gl.getParameter(37445), 'Apple Inc.', 'WebGL vendor must come from profile');
assert.equal(gl.getParameter(37446), 'Apple GPU', 'WebGL renderer must come from profile');

vm.runInContext(
  "if(window.__h2phoneFingerprint){var s=window.__h2phoneFingerprint;if(typeof s.disable==='function')s.disable();else s.enabled=false;}",
  firstContext,
);
assert.equal(firstContext.navigator.userAgent, 'original', 'disable must restore the original User-Agent');
assert.equal(firstContext.screen.width, 1, 'disable must restore the original screen width');
assert.equal(firstContext.window.devicePixelRatio, 1, 'disable must restore the original DPR');
assert.equal(firstContext.navigator.hardwareConcurrency, 2, 'disable must restore the original CPU count');
assert.equal(gl.getParameter(37445), 'original:37445', 'disable must restore the original WebGL getter');

function CanvasRenderingContext2D() {}
CanvasRenderingContext2D.prototype.getImageData = function () {};
CanvasRenderingContext2D.prototype.measureText = function () {};
function AudioBuffer() {}
AudioBuffer.prototype.getChannelData = function () {};
AudioBuffer.prototype.copyFromChannel = function () {};
function HTMLMediaElement() {}
HTMLMediaElement.prototype.canPlayType = function () {};
function MediaSource() {}
MediaSource.isTypeSupported = function () {};
const document = { fonts: { check() {} } };
const nativeAPIContext = contextWithNavigator();
Object.assign(nativeAPIContext, { CanvasRenderingContext2D, AudioBuffer, HTMLMediaElement, MediaSource, document });
const nativeAPIs = {
  canvasRead: CanvasRenderingContext2D.prototype.getImageData,
  canvasMeasure: CanvasRenderingContext2D.prototype.measureText,
  audioRead: AudioBuffer.prototype.getChannelData,
  audioCopy: AudioBuffer.prototype.copyFromChannel,
  codec: HTMLMediaElement.prototype.canPlayType,
  mediaSource: MediaSource.isTypeSupported,
  fontCheck: document.fonts.check,
};
vm.runInContext(buildScript('Profile/1', profile, 5), nativeAPIContext);
assert.equal(CanvasRenderingContext2D.prototype.getImageData, nativeAPIs.canvasRead, 'Canvas data must remain WebKit-native');
assert.equal(CanvasRenderingContext2D.prototype.measureText, nativeAPIs.canvasMeasure, 'Canvas text metrics must remain WebKit-native');
assert.equal(AudioBuffer.prototype.getChannelData, nativeAPIs.audioRead, 'Audio data must remain WebKit-native');
assert.equal(AudioBuffer.prototype.copyFromChannel, nativeAPIs.audioCopy, 'Audio channel copies must remain WebKit-native');
assert.equal(HTMLMediaElement.prototype.canPlayType, nativeAPIs.codec, 'Codec support must remain WebKit-native');
assert.equal(MediaSource.isTypeSupported, nativeAPIs.mediaSource, 'MediaSource support must remain WebKit-native');
assert.equal(document.fonts.check, nativeAPIs.fontCheck, 'Font checks must remain WebKit-native');

const malformedContext = contextWithNavigator();
const malformedProfile = {
  screenWidth: '430',
  screenHeight: null,
  screenScale: {},
  cores: true,
  maxTouchPoints: -1,
  webglVendor: 7,
  webglRenderer: 'x'.repeat(129),
};
vm.runInContext(buildScript(null, malformedProfile, 3), malformedContext);
assert.equal(malformedContext.navigator.userAgent, '', 'non-string User-Agent must fall back to a safe string');
assert.equal(malformedContext.screen.width, 390, 'invalid screen width must use a numeric fallback');
assert.equal(malformedContext.screen.height, 844, 'invalid screen height must use a numeric fallback');
assert.equal(malformedContext.window.devicePixelRatio, 3, 'invalid DPR must use a numeric fallback');
assert.equal(malformedContext.navigator.hardwareConcurrency, 6, 'invalid CPU count must use a numeric fallback');
assert.equal(malformedContext.navigator.maxTouchPoints, 5, 'invalid touch count must use a numeric fallback');
const malformedGL = new malformedContext.WebGLRenderingContext();
assert.equal(malformedGL.getParameter(37445), 'Apple Inc.', 'invalid WebGL vendor must use a string fallback');
assert.equal(malformedGL.getParameter(37446), 'Apple GPU', 'oversized WebGL renderer must use a string fallback');

const safariContext = contextWithNavigator();
safariContext.Date = class extends Date {};
safariContext.Date.prototype.getTimezoneOffset = () => 123;
vm.runInContext(buildScript('Safari/16.6', profile, 3, true), safariContext);
assert.equal(safariContext.navigator.userAgent, 'Safari/16.6', 'Safari must use the profile User-Agent');
assert.equal(safariContext.screen.width, 430, 'Safari screen width must come from profile');
assert.equal(safariContext.navigator.hardwareConcurrency, 6, 'Safari CPU count must come from profile');
assert.equal(safariContext.navigator.language, 'en-US', 'Safari language must remain native');
assert.equal(vm.runInContext('new Date().getTimezoneOffset()', safariContext), 123, 'Safari timezone must remain native');
const safariGL = new safariContext.WebGLRenderingContext();
assert.equal(safariGL.getParameter(37445), 'original:37445', 'Safari WebGL must remain native');
assert.equal(safariGL.getParameter(37446), 'original:37446', 'Safari WebGL renderer must remain native');
vm.runInContext(
  "if(window.__h2phoneFingerprint){var s=window.__h2phoneFingerprint;if(typeof s.disable==='function')s.disable();else s.enabled=false;}",
  safariContext,
);
assert.equal(safariContext.navigator.userAgent, 'original', 'Safari must restore the original User-Agent when Fake is disabled');
assert.equal(safariContext.screen.width, 1, 'Safari must restore the original screen width when Fake is disabled');

const browserProfileBlock = objectiveC.match(/BrowserProfile\([^)]*\)\s*\{([\s\S]*?)\n\}/);
assert.ok(browserProfileBlock, 'browser profile allowlist must exist');
for (const sensitiveKey of ['uuid', 'idfa', 'imei', 'imei2']) {
  assert.equal(browserProfileBlock[1].includes(`@"${sensitiveKey}"`), false, `${sensitiveKey} must not enter browser payload`);
}

console.log('Web fingerprint script tests passed.');
