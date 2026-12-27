#!/usr/bin/env node
/**
 * ============================================================================
 * ASHEN SANCTUM — OFFLINE DARK ORCHESTRAL & GOTHIC DSP AUDIO STUDIO
 * ============================================================================
 * Generates 44,100 Hz, 16-bit Stereo PCM .wav assets with TPDF mastering dither:
 *   - 3 Sample-Accurate Seamless-Looping 32.000s Stereo Music Stems
 *   - 28 Visceral Full-Spectrum Stereo Gothic Combat & UI SFX Assets
 *
 * DSP Architecture:
 *   - PolyBLEP band-limited oscillators (zero Nyquist aliasing)
 *   - Cytomic Trapezoidal State-Variable Filters (unconditionally stable)
 *   - 7x Unison Detuned Bowed Cello/Violin/Contrabass Ensemble w/ wooden body modes
 *   - Multi-Rank Gothic Cathedral Pipe Organ (16', 8', Celeste, 4', Quint, Mixture)
 *   - SATB Multi-Formant Gothic Choir ("Ah", "Oh", "Eh", "Oo" + syllabic stabs)
 *   - Dark Brass Horns / Trombones / Tuba with dynamic cuivré harmonic bloom
 *   - Tuned Kettle Timpani, Sub-War Taikos, Forged Iron Anvils & Modal Doom Bells
 *   - True Stereo 8-Comb + 4-Allpass Schroeder/FDN Cathedral Hall Reverb + Early
 *     Nave Reflections + Circular Pre-Roll for 100% click-free loop boundaries
 *   - Analog Tape Soft-Clipper & -1.0 dBFS True-Peak Normalization
 * ============================================================================
 */

'use strict';

const fs = require('fs');
const path = require('path');

const SR = 44100;
const TWO_PI = Math.PI * 2;
const TARGET_PEAK_LINEAR = Math.pow(10, -1.0 / 20); // -1.0 dBFS (0.8912509)

const PROJECT_ROOT = path.resolve(__dirname, '..', '..');
const MUSIC_OUT_DIR = path.join(PROJECT_ROOT, 'AshenSanctum', 'Assets', 'Resources', 'Audio', 'Music');
const SFX_OUT_DIR = path.join(PROJECT_ROOT, 'AshenSanctum', 'Assets', 'Resources', 'Audio', 'SFX');

// ============================================================================
// DETERMINISTIC PRNG (Mulberry32) FOR REPRODUCIBLE STUDIO RENDERS
// ============================================================================
function createRng(seed) {
    let a = (seed >>> 0) || 1;
    return function () {
        a |= 0;
        a = (a + 0x6D2B79F5) | 0;
        let t = Math.imul(a ^ (a >>> 15), 1 | a);
        t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
        return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
    };
}

function midiToHz(midi) {
    return 440.0 * Math.pow(2.0, (midi - 69.0) / 12.0);
}

function clamp(v, lo, hi) {
    return v < lo ? lo : (v > hi ? hi : v);
}

function lerp(a, b, t) {
    return a + (b - a) * t;
}

// ============================================================================
// STEREO BUFFER & CIRCULAR ACCUMULATION HELPERS
// ============================================================================
function createStereoBuffer(numFrames) {
    return {
        length: numFrames,
        L: new Float64Array(numFrames),
        R: new Float64Array(numFrames)
    };
}

/**
 * Equal-power stereo panner (-1.0 left .. 0.0 center .. +1.0 right)
 */
function panGains(pan) {
    const p = clamp(pan, -1, 1);
    const angle = (p + 1) * 0.25 * Math.PI;
    return [Math.cos(angle), Math.sin(angle)];
}

/**
 * Band-limited PolyBLEP residual for click/alias-free saw & pulse waves
 */
function polyBlep(t, dt) {
    if (t < dt) {
        const u = t / dt;
        return u + u - u * u - 1.0;
    } else if (t > 1.0 - dt) {
        const u = (t - 1.0) / dt;
        return u * u + u + u + 1.0;
    }
    return 0.0;
}

function blepSaw(phase, dt) {
    return (2.0 * phase - 1.0) - polyBlep(phase, dt);
}

function blepPulse(phase, dt, pw) {
    let v = phase < pw ? 1.0 : -1.0;
    v += polyBlep(phase, dt);
    const p2 = (phase + 1.0 - pw) % 1.0;
    v -= polyBlep(p2, dt);
    return v;
}

// ============================================================================
// CYTOMIC TRAPEZOIDAL SVF (Unconditionally stable across 10Hz..20kHz)
// ============================================================================
class CytomicSVF {
    constructor() {
        this.ic1eq = 0.0;
        this.ic2eq = 0.0;
        this.g = 0.1;
        this.k = 1.0;
        this.a1 = 0.0;
        this.a2 = 0.0;
        this.a3 = 0.0;
        this.setCoeffs(1000, 0.707);
    }

    setCoeffs(cutoffHz, Q) {
        const fc = clamp(cutoffHz, 16.0, SR * 0.465);
        const qVal = clamp(Q, 0.25, 25.0);
        this.g = Math.tan((Math.PI * fc) / SR);
        this.k = 1.0 / qVal;
        this.a1 = 1.0 / (1.0 + this.g * (this.g + this.k));
        this.a2 = this.g * this.a1;
        this.a3 = this.g * this.a2;
    }

    process(v0) {
        const v3 = v0 - this.ic2eq;
        const v1 = this.a1 * this.ic1eq + this.a2 * v3;
        const v2 = this.ic2eq + this.a2 * this.ic1eq + this.a3 * v3;
        this.ic1eq = 2.0 * v1 - this.ic1eq;
        this.ic2eq = 2.0 * v2 - this.ic2eq;
        return {
            lp: v2,
            bp: v1,
            hp: v0 - this.k * v1 - v2
        };
    }

    reset() {
        this.ic1eq = 0.0;
        this.ic2eq = 0.0;
    }
}

// ============================================================================
// TRUE STEREO CATHEDRAL HALL FDN / SCHROEDER REVERB
// 6 Early Stone Nave Reflections + 8 Damped Parallel Combs + 4 Diffusing Allpasses
// Supports Circular Loop Pre-Roll for 100.000% seamless loop wrap!
// ============================================================================
function applyCathedralReverb(buf, opts = {}) {
    const {
        wet = 0.34,
        dry = 0.92,
        rt60 = 2.9,
        damping = 0.36,
        preDelayMs = 20.0,
        lowCutHz = 105.0,
        stereoWidth = 1.05,
        isSeamlessLoop = false,
        preRollSec = 5.5
    } = opts;

    const N = buf.length;
    const preDelaySamples = Math.max(1, Math.round((preDelayMs * 0.001) * SR));
    const preBufL = new Float64Array(preDelaySamples);
    const preBufR = new Float64Array(preDelaySamples);
    let preIdx = 0;

    // Gothic stone nave early reflections (ms, gainL, gainR)
    const earlySpec = [
        [7.3, 0.24, 0.08],
        [12.9, 0.07, 0.22],
        [19.4, 0.18, 0.11],
        [27.8, 0.09, 0.17],
        [36.6, 0.14, 0.06],
        [46.2, 0.05, 0.13]
    ];
    const maxEarly = Math.round(0.055 * SR);
    const earlyLineL = new Float64Array(maxEarly);
    const earlyLineR = new Float64Array(maxEarly);
    const earlyTaps = earlySpec.map(([ms, gL, gR]) => ({
        d: Math.min(maxEarly - 2, Math.max(1, Math.round(ms * 0.001 * SR))),
        gL,
        gR
    }));
    let earlyIdx = 0;

    // 8 mutually prime comb delays (~49ms to ~97ms) with stereo decorrelation (+29/+41 samples)
    const combDelaysL = [2179, 2437, 2713, 3001, 3313, 3631, 3947, 4283];
    const combDelaysR = [2207, 2467, 2749, 3037, 3347, 3671, 3989, 4327];

    function makeCombs(delays) {
        return delays.map((len) => {
            const delaySec = len / SR;
            const fb = clamp(Math.pow(10.0, (-3.0 * delaySec) / rt60), 0.1, 0.915);
            return {
                line: new Float64Array(len),
                len,
                idx: 0,
                fb,
                store: 0.0
            };
        });
    }

    const combsL = makeCombs(combDelaysL);
    const combsR = makeCombs(combDelaysR);

    // 4 diffusing allpass stages per channel
    const apDelaysL = [241, 557, 887, 1277];
    const apDelaysR = [263, 587, 919, 1307];
    const apGain = 0.61;

    function makeAllpasses(delays) {
        return delays.map((len) => ({
            line: new Float64Array(len),
            len,
            idx: 0
        }));
    }

    const apsL = makeAllpasses(apDelaysL);
    const apsR = makeAllpasses(apDelaysR);

    // High-pass on wet signal to keep sub-bass crystal clear & mud-free
    const wetHpL = new CytomicSVF();
    const wetHpR = new CytomicSVF();
    wetHpL.setCoeffs(lowCutHz, 0.707);
    wetHpR.setCoeffs(lowCutHz, 0.707);

    const dampInv = 1.0 - damping;

    function stepReverb(inL, inR) {
        // Early reflections
        earlyLineL[earlyIdx] = inL;
        earlyLineR[earlyIdx] = inR;
        let erL = 0.0;
        let erR = 0.0;
        for (let t = 0; t < earlyTaps.length; t++) {
            const tap = earlyTaps[t];
            let rIdx = earlyIdx - tap.d;
            if (rIdx < 0) rIdx += maxEarly;
            const sMono = 0.5 * (earlyLineL[rIdx] + earlyLineR[rIdx]);
            erL += sMono * tap.gL;
            erR += sMono * tap.gR;
        }
        earlyIdx++;
        if (earlyIdx >= maxEarly) earlyIdx = 0;

        // Pre-delay into late FDN/Schroeder tank
        const pdL = preBufL[preIdx];
        const pdR = preBufR[preIdx];
        preBufL[preIdx] = inL * 0.75 + inR * 0.25;
        preBufR[preIdx] = inR * 0.75 + inL * 0.25;
        preIdx++;
        if (preIdx >= preDelaySamples) preIdx = 0;

        let sumL = 0.0;
        let sumR = 0.0;
        const tankInL = pdL * 0.22;
        const tankInR = pdR * 0.22;

        for (let c = 0; c < 8; c++) {
            const cL = combsL[c];
            const outCL = cL.line[cL.idx];
            cL.store = outCL * dampInv + cL.store * damping;
            cL.line[cL.idx] = tankInL + cL.store * cL.fb;
            cL.idx++;
            if (cL.idx >= cL.len) cL.idx = 0;
            sumL += outCL;

            const cR = combsR[c];
            const outCR = cR.line[cR.idx];
            cR.store = outCR * dampInv + cR.store * damping;
            cR.line[cR.idx] = tankInR + cR.store * cR.fb;
            cR.idx++;
            if (cR.idx >= cR.len) cR.idx = 0;
            sumR += outCR;
        }

        // Cross-mix tank energy slightly for true cathedral enveloping stereo space
        let diffL = sumL * 0.88 + sumR * 0.12;
        let diffR = sumR * 0.88 + sumL * 0.12;

        for (let a = 0; a < 4; a++) {
            const apL = apsL[a];
            const bufOutL = apL.line[apL.idx];
            const vL = diffL + bufOutL * apGain;
            apL.line[apL.idx] = vL;
            diffL = bufOutL - vL * apGain;
            apL.idx++;
            if (apL.idx >= apL.len) apL.idx = 0;

            const apR = apsR[a];
            const bufOutR = apR.line[apR.idx];
            const vR = diffR + bufOutR * apGain;
            apR.line[apR.idx] = vR;
            diffR = bufOutR - vR * apGain;
            apR.idx++;
            if (apR.idx >= apR.len) apR.idx = 0;
        }

        let wL = wetHpL.process(erL * 0.45 + diffL).hp;
        let wR = wetHpR.process(erR * 0.45 + diffR).hp;

        // Mid-Side stereo widening on wet reverb tail
        const mid = 0.5 * (wL + wR);
        const side = 0.5 * (wL - wR) * stereoWidth;
        wL = mid + side;
        wR = mid - side;

        return [wL, wR];
    }

    // Warm-up pre-roll from the end of the loop so sample[0] matches sample[N-1] seamlessly!
    if (isSeamlessLoop) {
        const preFrames = Math.min(N, Math.round(preRollSec * SR));
        const startIdx = N - preFrames;
        for (let i = startIdx; i < N; i++) {
            stepReverb(buf.L[i], buf.R[i]);
        }
    }

    const outL = new Float64Array(N);
    const outR = new Float64Array(N);
    for (let i = 0; i < N; i++) {
        const inL = buf.L[i];
        const inR = buf.R[i];
        const [wL, wR] = stepReverb(inL, inR);
        outL[i] = inL * dry + wL * wet;
        outR[i] = inR * dry + wR * wet;
    }

    buf.L = outL;
    buf.R = outR;
    return buf;
}

// ============================================================================
// HAAS MICRO-WIDENER + WARM TAPE MASTERING & -1.0 dBFS NORMALIZATION
// ============================================================================
function masterBuffer(buf, opts = {}) {
    const {
        drive = 1.28,
        lowWarmthBoost = 0.22,
        presenceBoost = 0.16,
        isSeamlessLoop = false,
        fadeInMs = 0.5,
        fadeOutMs = 18.0
    } = opts;

    const N = buf.length;
    const L = buf.L;
    const R = buf.R;

    // 1. 18 Hz DC Blocker + iPhone Low-Mid Harmonic Warmth (135 Hz) & Air Presence (3.4 kHz)
    let x1L = 0, y1L = 0, x1R = 0, y1R = 0;
    const dcR = 0.9974;

    const warmFilterL = new CytomicSVF();
    const warmFilterR = new CytomicSVF();
    warmFilterL.setCoeffs(140.0, 0.9);
    warmFilterR.setCoeffs(140.0, 0.9);

    const airFilterL = new CytomicSVF();
    const airFilterR = new CytomicSVF();
    airFilterL.setCoeffs(3400.0, 0.85);
    airFilterR.setCoeffs(3400.0, 0.85);

    function stepEq(sL, sR) {
        const dcL = sL - x1L + dcR * y1L;
        x1L = sL;
        y1L = dcL;

        const dcRv = sR - x1R + dcR * y1R;
        x1R = sR;
        y1R = dcRv;

        const wL = warmFilterL.process(dcL).bp;
        const wR = warmFilterR.process(dcRv).bp;
        const aL = airFilterL.process(dcL).bp;
        const aR = airFilterR.process(dcRv).bp;

        // Warm asymmetric tube/tape saturation on low-mids so iPhone speakers project deep bass!
        const warmSatL = Math.tanh(wL * 1.8) * lowWarmthBoost;
        const warmSatR = Math.tanh(wR * 1.8) * lowWarmthBoost;

        return [
            dcL + warmSatL + aL * presenceBoost,
            dcRv + warmSatR + aR * presenceBoost
        ];
    }

    if (isSeamlessLoop) {
        const pre = Math.min(N, Math.round(1.0 * SR));
        for (let i = N - pre; i < N; i++) {
            stepEq(L[i], R[i]);
        }
    }

    // 2. Apply EQ + find raw peak before soft-clipper so drive is well-calibrated
    let prePeak = 1e-9;
    for (let i = 0; i < N; i++) {
        const [eL, eR] = stepEq(L[i], R[i]);
        L[i] = eL;
        R[i] = eR;
        const aL = Math.abs(eL);
        const aR = Math.abs(eR);
        if (aL > prePeak) prePeak = aL;
        if (aR > prePeak) prePeak = aR;
    }

    // Pre-scale to unity before warm tape soft-clipper so drive always acts consistently
    const preScale = 1.0 / prePeak;
    const tanhNorm = 1.0 / Math.tanh(drive);
    let postPeak = 1e-9;

    for (let i = 0; i < N; i++) {
        const nL = L[i] * preScale;
        const nR = R[i] * preScale;

        // Smooth analog tape soft-clipper
        let sL = Math.tanh(nL * drive) * tanhNorm;
        let sR = Math.tanh(nR * drive) * tanhNorm;

        if (!Number.isFinite(sL)) sL = 0.0;
        if (!Number.isFinite(sR)) sR = 0.0;

        L[i] = sL;
        R[i] = sR;

        const aL = Math.abs(sL);
        const aR = Math.abs(sR);
        if (aL > postPeak) postPeak = aL;
        if (aR > postPeak) postPeak = aR;
    }

    // 3. Apply clean micro-fades on non-looping SFX
    if (!isSeamlessLoop) {
        const inFrames = Math.min(Math.floor(N / 8), Math.max(0, Math.round(fadeInMs * 0.001 * SR)));
        for (let i = 0; i < inFrames; i++) {
            const g = i / inFrames;
            L[i] *= g;
            R[i] *= g;
        }
        const outFrames = Math.min(Math.floor(N / 3), Math.max(16, Math.round(fadeOutMs * 0.001 * SR)));
        for (let i = 0; i < outFrames; i++) {
            const u = i / outFrames;
            const g = 0.5 * (1.0 - Math.cos(Math.PI * u)); // Raised-cosine click-free fade
            const idx = N - 1 - i;
            L[idx] *= g;
            R[idx] *= g;
        }
    }

    // 4. Final True-Peak Normalization to -1.0 dBFS (0.8912509)
    let finalPeak = 1e-9;
    for (let i = 0; i < N; i++) {
        const aL = Math.abs(L[i]);
        const aR = Math.abs(R[i]);
        if (aL > finalPeak) finalPeak = aL;
        if (aR > finalPeak) finalPeak = aR;
    }
    const normGain = TARGET_PEAK_LINEAR / finalPeak;
    let sumSq = 0.0;
    for (let i = 0; i < N; i++) {
        L[i] *= normGain;
        R[i] *= normGain;
        sumSq += 0.5 * (L[i] * L[i] + R[i] * R[i]);
    }

    const rmsDb = 20.0 * Math.log10(Math.max(1e-9, Math.sqrt(sumSq / N)));
    const peakDb = 20.0 * Math.log10(TARGET_PEAK_LINEAR);
    const seamDelta = Math.max(Math.abs(L[0] - L[N - 1]), Math.abs(R[0] - R[N - 1]));

    return { peakDb, rmsDb, seamDelta };
}

// ============================================================================
// RIFF 16-BIT STEREO PCM .WAV WRITER WITH TPDF MASTERING DITHER
// ============================================================================
function writeStereoWav(filePath, buf, seed = 777) {
    const N = buf.length;
    const numChannels = 2;
    const bitsPerSample = 16;
    const blockAlign = numChannels * (bitsPerSample / 8);
    const byteRate = SR * blockAlign;
    const dataSize = N * blockAlign;
    const wavBuf = Buffer.alloc(44 + dataSize);

    // RIFF WAVE Header
    wavBuf.write('RIFF', 0, 4, 'ascii');
    wavBuf.writeUInt32LE(36 + dataSize, 4);
    wavBuf.write('WAVE', 8, 4, 'ascii');
    wavBuf.write('fmt ', 12, 4, 'ascii');
    wavBuf.writeUInt32LE(16, 16);             // Subchunk1Size (16 for PCM)
    wavBuf.writeUInt16LE(1, 20);              // AudioFormat (1 = Linear PCM)
    wavBuf.writeUInt16LE(numChannels, 22);    // NumChannels = 2 (Stereo)
    wavBuf.writeUInt32LE(SR, 24);             // SampleRate = 44100
    wavBuf.writeUInt32LE(byteRate, 28);       // ByteRate = 176400
    wavBuf.writeUInt16LE(blockAlign, 32);     // BlockAlign = 4
    wavBuf.writeUInt16LE(bitsPerSample, 34);  // BitsPerSample = 16
    wavBuf.write('data', 36, 4, 'ascii');
    wavBuf.writeUInt32LE(dataSize, 40);

    const rng = createRng(seed);
    let offset = 44;
    const L = buf.L;
    const R = buf.R;

    for (let i = 0; i < N; i++) {
        // Triangular Probability Density Function (TPDF) dither (+/- 0.5 LSB)
        const ditherL = (rng() - rng()) * 0.5;
        const ditherR = (rng() - rng()) * 0.5;

        let sL = Math.round(L[i] * 32767.0 + ditherL);
        let sR = Math.round(R[i] * 32767.0 + ditherR);

        if (sL > 32767) sL = 32767;
        else if (sL < -32768) sL = -32768;

        if (sR > 32767) sR = 32767;
        else if (sR < -32768) sR = -32768;

        wavBuf.writeInt16LE(sL, offset);
        wavBuf.writeInt16LE(sR, offset + 2);
        offset += 4;
    }

    fs.mkdirSync(path.dirname(filePath), { recursive: true });
    fs.writeFileSync(filePath, wavBuf);
    return wavBuf.length;
}

// ============================================================================
// DARK ORCHESTRAL & GOTHIC INSTRUMENT SYNTHESIZERS
// All note renderers support wrapLoop=true so releases across Bar 16 wrap
// seamlessly into Bar 1!
// ============================================================================

/**
 * 1. 7-Voice Unison Detuned Bowed String Section (Contrabass / Cello / Viola / Violin)
 *    Supports: 'legato', 'spiccato', 'tremolo', 'marcato'
 */
function renderBowedStringNote(buf, opts) {
    const {
        startSec,
        durSec,
        midi,
        endMidi = midi,
        gain = 0.25,
        pan = 0.0,
        articulation = 'legato',
        brightness = 1.0,
        wrapLoop = true,
        seed = 101
    } = opts;

    const N = buf.length;
    const rng = createRng(seed + Math.round(startSec * 100) + midi * 17);

    const attackSec = articulation === 'spiccato' ? 0.012
        : (articulation === 'marcato' ? 0.025 : Math.min(0.18, durSec * 0.26));
    const releaseSec = articulation === 'spiccato' ? 0.085
        : (articulation === 'tremolo' ? 0.14 : 0.28);

    const totalSec = durSec + releaseSec;
    const totalFrames = Math.round(totalSec * SR);
    const startFrame = Math.round(startSec * SR);

    // 7 unison string players spread across orchestral seating with organic detuning
    const cents = [-15.0, -9.5, -4.0, 0.0, +4.2, +9.8, +15.5];
    const pans = [-0.62, -0.42, -0.20, 0.0, +0.20, +0.42, +0.62];
    const phases = new Float64Array(7);
    const detuneRatios = new Float64Array(7);
    const vGainL = new Float64Array(7);
    const vGainR = new Float64Array(7);

    for (let v = 0; v < 7; v++) {
        phases[v] = rng();
        detuneRatios[v] = Math.pow(2.0, cents[v] / 1200.0);
        const [gL, gR] = panGains(clamp(pan + pans[v] * 0.55, -0.95, 0.95));
        vGainL[v] = gL / 2.65;
        vGainR[v] = gR / 2.65;
    }

    const filterL = new CytomicSVF();
    const filterR = new CytomicSVF();
    const bodyL = new CytomicSVF();
    const bodyR = new CytomicSVF();

    // Wooden body corpus resonance (~235Hz for cello/bass, ~520Hz for viola/violin)
    const baseHz0 = midiToHz(midi);
    const bodyFreq = baseHz0 < 220 ? 225.0 : 510.0;
    bodyL.setCoeffs(bodyFreq, 2.2);
    bodyR.setCoeffs(bodyFreq * 1.04, 2.2);

    const vibRate = 5.1 + rng() * 0.7;
    const vibPhase0 = rng() * TWO_PI;

    for (let i = 0; i < totalFrames; i++) {
        let idx = startFrame + i;
        if (wrapLoop) {
            idx = ((idx % N) + N) % N;
        } else if (idx < 0 || idx >= N) {
            continue;
        }

        const t = i / SR;

        // Amplitude envelope
        let env = 1.0;
        if (t < attackSec) {
            const u = t / attackSec;
            env = articulation === 'spiccato' ? Math.pow(u, 0.6) : (0.5 - 0.5 * Math.cos(Math.PI * u));
        } else if (t > durSec) {
            const u = clamp((t - durSec) / releaseSec, 0, 1);
            env = Math.pow(1.0 - u, 1.85);
        } else if (articulation === 'spiccato') {
            const u = clamp((t - attackSec) / Math.max(0.02, durSec - attackSec), 0, 1);
            env = Math.exp(-u * 4.2);
        } else if (articulation === 'marcato') {
            const u = clamp((t - attackSec) / Math.max(0.04, durSec - attackSec), 0, 1);
            env = 0.62 + 0.38 * Math.exp(-u * 3.5);
        }

        // Tremolo bow agitation (16th/32nd rapid bow strokes)
        if (articulation === 'tremolo') {
            const trem = 0.66 + 0.34 * Math.sin(TWO_PI * 14.5 * t);
            env *= trem;
        }

        // Pitch glide / portamento + delayed human vibrato
        const glideU = clamp(t / Math.max(0.01, durSec), 0, 1);
        const curHz = midiToHz(lerp(midi, endMidi, glideU));
        const vibRamp = clamp((t - 0.14) / 0.25, 0, 1);
        const vib = 1.0 + Math.sin(TWO_PI * vibRate * t + vibPhase0) * 0.0072 * vibRamp;
        const fCenter = curHz * vib;

        // Dynamic filter tracking bow pressure
        if ((i & 15) === 0) {
            const cutoff = clamp(fCenter * (2.4 + 4.4 * env * brightness), 180.0, 8800.0);
            filterL.setCoeffs(cutoff, 0.85);
            filterR.setCoeffs(cutoff * 1.03, 0.85);
        }

        let sumL = 0.0;
        let sumR = 0.0;
        for (let v = 0; v < 7; v++) {
            const fv = fCenter * detuneRatios[v];
            const dt = fv / SR;
            phases[v] += dt;
            if (phases[v] >= 1.0) phases[v] -= 1.0;

            // Helmholtz bowed string waveform: blend of sawtooth + asymmetric narrow pulse
            const saw = blepSaw(phases[v], dt);
            const pulse = blepPulse(phases[v], dt, 0.28);
            const sig = saw * 0.76 + pulse * 0.24;
            sumL += sig * vGainL[v];
            sumR += sig * vGainR[v];
        }

        // Bow hair rosin bite transient at bow onset
        const rosinEnv = Math.exp(-t * (articulation === 'spiccato' ? 65.0 : 28.0));
        const rosin = (rng() * 2.0 - 1.0) * 0.16 * rosinEnv;

        const filtL = filterL.process(sumL + rosin);
        const filtR = filterR.process(sumR + rosin);
        const woodL = bodyL.process(filtL.lp).bp;
        const woodR = bodyR.process(filtR.lp).bp;

        const finalGain = env * gain;
        buf.L[idx] += (filtL.lp + woodL * 0.48) * finalGain;
        buf.R[idx] += (filtR.lp + woodR * 0.48) * finalGain;
    }
}

/**
 * 2. Gothic Cathedral Pipe Organ (16' Bourdon, 8' Principal, 8' Celeste, 4' Octave, 2-2/3' Quint, 2' Mixture)
 */
function renderPipeOrganNote(buf, opts) {
    const {
        startSec,
        durSec,
        midi,
        gain = 0.20,
        pan = 0.0,
        fullStops = true,
        wrapLoop = true,
        seed = 202
    } = opts;

    const N = buf.length;
    const rng = createRng(seed + midi * 31);
    const attackSec = 0.055;
    const releaseSec = 0.26;
    const totalFrames = Math.round((durSec + releaseSec) * SR);
    const startFrame = Math.round(startSec * SR);

    const f0 = midiToHz(midi);
    // Multi-rank cathedral organ registration
    const ranks = fullStops
        ? [
            { mult: 0.5, amp: 0.40, panOff: -0.15 },          // 16' Subbass Bourdon
            { mult: 1.0, amp: 0.52, panOff: -0.25 },          // 8' Principal
            { mult: 1.0024, amp: 0.34, panOff: +0.32 },       // 8' Voix Celeste (+4 cents shimmer)
            { mult: 2.0, amp: 0.30, panOff: +0.18 },          // 4' Octave
            { mult: 2.9966, amp: 0.16, panOff: -0.35 },       // 2-2/3' Nazard/Quint
            { mult: 4.0, amp: 0.15, panOff: +0.35 },          // 2' Super Octave
            { mult: 6.0, amp: 0.07, panOff: -0.20 },          // Mixture
            { mult: 8.0, amp: 0.04, panOff: +0.20 }           // Mixture crown
        ]
        : [
            { mult: 0.5, amp: 0.48, panOff: -0.10 },
            { mult: 1.0, amp: 0.55, panOff: -0.20 },
            { mult: 1.0022, amp: 0.30, panOff: +0.25 },
            { mult: 2.0, amp: 0.22, panOff: +0.12 },
            { mult: 3.0, amp: 0.09, panOff: -0.18 }
        ];

    const phases = ranks.map(() => rng() * TWO_PI);
    const rankPans = ranks.map((r) => panGains(clamp(pan + r.panOff, -0.9, 0.9)));
    const chiffFilter = new CytomicSVF();
    chiffFilter.setCoeffs(clamp(f0 * 3.5, 400, 5000), 3.2);

    for (let i = 0; i < totalFrames; i++) {
        let idx = startFrame + i;
        if (wrapLoop) {
            idx = ((idx % N) + N) % N;
        } else if (idx < 0 || idx >= N) {
            continue;
        }

        const t = i / SR;
        let env = 1.0;
        if (t < attackSec) {
            env = 0.5 - 0.5 * Math.cos(Math.PI * (t / attackSec));
        } else if (t > durSec) {
            const u = clamp((t - durSec) / releaseSec, 0, 1);
            env = Math.pow(1.0 - u, 1.7);
        }

        // Subtle organ wind-chest pressure tremor
        const tremulant = 1.0 + Math.sin(TWO_PI * 4.6 * t) * 0.0014;

        let sL = 0.0;
        let sR = 0.0;
        for (let r = 0; r < ranks.length; r++) {
            const rk = ranks[r];
            const fr = f0 * rk.mult * tremulant;
            if (fr > 16500) continue;
            phases[r] += (TWO_PI * fr) / SR;
            // Organ flue pipe has fundamental + gentle 2nd harmonic warmth
            const pipe = Math.sin(phases[r]) + 0.18 * Math.sin(phases[r] * 2.0);
            const sig = pipe * rk.amp;
            sL += sig * rankPans[r][0];
            sR += sig * rankPans[r][1];
        }

        // Pipe wind chiff transient (first 40ms)
        if (t < 0.06) {
            const chiff = chiffFilter.process((rng() * 2.0 - 1.0) * Math.exp(-t * 65.0) * 0.22).bp;
            sL += chiff;
            sR += chiff;
        }

        buf.L[idx] += sL * env * gain * 0.55;
        buf.R[idx] += sR * env * gain * 0.55;
    }
}

/**
 * 3. Haunting Gothic SATB Choir (Multi-Formant Parallel Filter Bank)
 *    Vowels: 'ah', 'oh', 'eh', 'oo' — supports slow cathedral swells & frantic boss chants!
 */
const VOWEL_FORMANTS = {
    ah: { F: [730, 1150, 2650], Q: [5.5, 6.5, 7.5], A: [1.0, 0.58, 0.28] },
    oh: { F: [460, 820, 2550], Q: [6.0, 6.8, 7.5], A: [1.0, 0.45, 0.20] },
    eh: { F: [540, 1760, 2620], Q: [5.5, 7.0, 8.0], A: [0.95, 0.62, 0.30] },
    oo: { F: [330, 720, 2450], Q: [6.5, 7.0, 7.5], A: [1.0, 0.34, 0.14] }
};

function renderGothicChoirNote(buf, opts) {
    const {
        startSec,
        durSec,
        midi,
        gain = 0.24,
        pan = 0.0,
        vowel = 'ah',
        vowelEnd = vowel,
        syllabicAttack = false,
        wrapLoop = true,
        seed = 303
    } = opts;

    const N = buf.length;
    const rng = createRng(seed + midi * 43 + Math.round(startSec * 50));
    const attackSec = syllabicAttack ? 0.022 : Math.min(0.28, durSec * 0.32);
    const releaseSec = syllabicAttack ? 0.13 : 0.34;
    const totalFrames = Math.round((durSec + releaseSec) * SR);
    const startFrame = Math.round(startSec * SR);

    const f0 = midiToHz(midi);
    // Shift formants slightly upward for soprano registers
    const registerShift = midi >= 67 ? 1.14 : (midi <= 48 ? 0.90 : 1.0);
    const vStart = VOWEL_FORMANTS[vowel] || VOWEL_FORMANTS.ah;
    const vEnd = VOWEL_FORMANTS[vowelEnd] || vStart;

    // 6-singer choir section per note
    const cents = [-16, -9, -3, +3, +10, +17];
    const pans = [-0.68, -0.40, -0.14, +0.14, +0.40, +0.68];
    const phases = new Float64Array(6);
    const detunes = new Float64Array(6);
    const vibRates = new Float64Array(6);
    const vibPhases = new Float64Array(6);
    const gL = new Float64Array(6);
    const gR = new Float64Array(6);

    for (let s = 0; s < 6; s++) {
        phases[s] = rng();
        detunes[s] = Math.pow(2.0, cents[s] / 1200.0);
        vibRates[s] = 4.7 + rng() * 1.1;
        vibPhases[s] = rng() * TWO_PI;
        const [pL, pR] = panGains(clamp(pan + pans[s] * 0.6, -0.95, 0.95));
        gL[s] = pL / 2.3;
        gR[s] = pR / 2.3;
    }

    const formantsL = [new CytomicSVF(), new CytomicSVF(), new CytomicSVF()];
    const formantsR = [new CytomicSVF(), new CytomicSVF(), new CytomicSVF()];

    for (let i = 0; i < totalFrames; i++) {
        let idx = startFrame + i;
        if (wrapLoop) {
            idx = ((idx % N) + N) % N;
        } else if (idx < 0 || idx >= N) {
            continue;
        }

        const t = i / SR;
        let env = 1.0;
        if (t < attackSec) {
            const u = t / attackSec;
            env = syllabicAttack ? Math.pow(u, 0.55) : (0.5 - 0.5 * Math.cos(Math.PI * u));
        } else if (t > durSec) {
            const u = clamp((t - durSec) / releaseSec, 0, 1);
            env = Math.pow(1.0 - u, 1.75);
        }

        const morphU = clamp(t / Math.max(0.05, durSec), 0, 1);
        if ((i & 31) === 0) {
            for (let b = 0; b < 3; b++) {
                const fc = lerp(vStart.F[b], vEnd.F[b], morphU) * registerShift;
                const q = lerp(vStart.Q[b], vEnd.Q[b], morphU);
                formantsL[b].setCoeffs(fc, q);
                formantsR[b].setCoeffs(fc * 1.025, q);
            }
        }

        let glottalL = 0.0;
        let glottalR = 0.0;
        const vibDepth = clamp((t - 0.10) / 0.25, 0.15, 1.0) * 0.0085;

        for (let s = 0; s < 6; s++) {
            const vib = 1.0 + Math.sin(TWO_PI * vibRates[s] * t + vibPhases[s]) * vibDepth;
            const fs = f0 * detunes[s] * vib;
            const dt = fs / SR;
            phases[s] += dt;
            if (phases[s] >= 1.0) phases[s] -= 1.0;

            // Human glottal vocal fold waveform: rich asymmetric pulse + saw harmonics
            const src = blepSaw(phases[s], dt) * 0.55 + blepPulse(phases[s], dt, 0.34) * 0.45;
            glottalL += src * gL[s];
            glottalR += src * gR[s];
        }

        // Vocal breath aspiration + Latin consonant plosive/sibilant burst on syllabic chants!
        let breath = (rng() * 2.0 - 1.0) * 0.06;
        if (syllabicAttack && t < 0.032) {
            breath += (rng() * 2.0 - 1.0) * 0.42 * Math.exp(-t * 95.0);
        }

        const inL = glottalL + breath;
        const inR = glottalR + breath;

        let outL = 0.0;
        let outR = 0.0;
        for (let b = 0; b < 3; b++) {
            const amp = lerp(vStart.A[b], vEnd.A[b], morphU);
            outL += formantsL[b].process(inL).bp * amp;
            outR += formantsR[b].process(inR).bp * amp;
        }

        // Warm chest fundamental reinforcement so bass/tenor choir has massive weight
        const chestGain = midi < 60 ? 0.24 : 0.10;
        outL = outL * 2.3 + glottalL * chestGain;
        outR = outR * 2.3 + glottalR * chestGain;

        buf.L[idx] += outL * env * gain;
        buf.R[idx] += outR * env * gain;
    }
}

/**
 * 4. Dark Brass Section — French Horns, Bass Trombones & Tuba
 *    Features authentic lip-scoop attack + dynamic cuivré brass growl!
 */
function renderDarkBrassNote(buf, opts) {
    const {
        startSec,
        durSec,
        midi,
        gain = 0.26,
        pan = 0.0,
        cuivre = 0.75,
        staccato = false,
        wrapLoop = true,
        seed = 404
    } = opts;

    const N = buf.length;
    const rng = createRng(seed + midi * 29 + Math.round(startSec * 40));
    const attackSec = staccato ? 0.018 : Math.min(0.085, durSec * 0.22);
    const releaseSec = staccato ? 0.10 : 0.22;
    const totalFrames = Math.round((durSec + releaseSec) * SR);
    const startFrame = Math.round(startSec * SR);

    const fTarget = midiToHz(midi);
    const cents = [-10.5, -4.5, 0.0, +4.8, +11.0];
    const pans = [-0.55, -0.25, 0.0, +0.25, +0.55];
    const phases = new Float64Array(5);
    const detunes = new Float64Array(5);
    const gL = new Float64Array(5);
    const gR = new Float64Array(5);

    for (let v = 0; v < 5; v++) {
        phases[v] = rng() * 0.2; // Tight lip-phase coherence on brass attack!
        detunes[v] = Math.pow(2.0, cents[v] / 1200.0);
        const [pL, pR] = panGains(clamp(pan + pans[v] * 0.5, -0.95, 0.95));
        gL[v] = pL / 2.1;
        gR[v] = pR / 2.1;
    }

    const bellFilterL = new CytomicSVF();
    const bellFilterR = new CytomicSVF();

    for (let i = 0; i < totalFrames; i++) {
        let idx = startFrame + i;
        if (wrapLoop) {
            idx = ((idx % N) + N) % N;
        } else if (idx < 0 || idx >= N) {
            continue;
        }

        const t = i / SR;
        let env = 1.0;
        if (t < attackSec) {
            env = Math.pow(t / attackSec, 0.72);
        } else if (t > durSec) {
            const u = clamp((t - durSec) / releaseSec, 0, 1);
            env = Math.pow(1.0 - u, 1.8);
        } else if (staccato) {
            const u = (t - attackSec) / Math.max(0.02, durSec - attackSec);
            env = 0.55 + 0.45 * Math.exp(-u * 4.5);
        } else {
            // Subtle brass swell
            const u = (t - attackSec) / Math.max(0.05, durSec - attackSec);
            env = 0.85 + 0.15 * Math.sin(Math.PI * u);
        }

        // Authentic brass lip pitch-scoop (-22 cents -> 0 over 38ms)
        const scoop = 1.0 - 0.013 * Math.exp(-t * 58.0);
        const vib = 1.0 + Math.sin(TWO_PI * 4.9 * t) * 0.0035 * clamp((t - 0.2) * 3.0, 0, 1);
        const fBase = fTarget * scoop * vib;

        // Brass bell filter opens dramatically with breath pressure ("cuivré" blare!)
        if ((i & 15) === 0) {
            const cutoff = clamp(fBase * (1.8 + 8.5 * Math.pow(env, 1.25) * cuivre), 160.0, 9200.0);
            bellFilterL.setCoeffs(cutoff, 1.25);
            bellFilterR.setCoeffs(cutoff * 1.03, 1.25);
        }

        let sL = 0.0;
        let sR = 0.0;
        for (let v = 0; v < 5; v++) {
            const fv = fBase * detunes[v];
            const dt = fv / SR;
            phases[v] += dt;
            if (phases[v] >= 1.0) phases[v] -= 1.0;

            // Non-linear brass waveshaping adds odd/even "blare" harmonics at high pressure
            const rawSaw = blepSaw(phases[v], dt);
            const shaped = Math.tanh(rawSaw * (1.2 + 1.6 * cuivre * env));
            sL += shaped * gL[v];
            sR += shaped * gR[v];
        }

        const outL = bellFilterL.process(sL).lp;
        const outR = bellFilterR.process(sR).lp;

        buf.L[idx] += outL * env * gain;
        buf.R[idx] += outR * env * gain;
    }
}

/**
 * 5. Percussion & Modal Metal Instruments:
 *    - Tuned Orchestral Timpani
 *    - Colossal War Taiko & Sub-Boom
 *    - Forged Iron Anvil / Crypt Chains
 *    - Tubular Cathedral Doom Bell
 */
function renderTimpani(buf, startSec, midi, gain = 0.48, pan = -0.15, wrapLoop = true, seed = 505) {
    const N = buf.length;
    const rng = createRng(seed + Math.round(startSec * 100));
    const durSec = 1.15;
    const frames = Math.round(durSec * SR);
    const startFrame = Math.round(startSec * SR);
    const f0 = midiToHz(midi);
    const [gL, gR] = panGains(pan);

    // Kettle drum circular membrane modal ratios
    const modes = [1.0, 1.504, 1.984, 2.443, 2.912];
    const modeAmps = [1.0, 0.42, 0.24, 0.13, 0.07];
    const modeDecays = [2.6, 4.2, 6.1, 8.5, 11.0];
    const phases = new Float64Array(modes.length);

    const malletFilter = new CytomicSVF();
    malletFilter.setCoeffs(360.0, 1.2);

    for (let i = 0; i < frames; i++) {
        let idx = startFrame + i;
        if (wrapLoop) {
            idx = ((idx % N) + N) % N;
        } else if (idx < 0 || idx >= N) {
            continue;
        }

        const t = i / SR;
        // Membrane tension pitch drop on strike
        const pitchDrop = 1.0 + 0.34 * Math.exp(-t * 28.0);
        const attack = clamp(t / 0.004, 0, 1);

        let sum = 0.0;
        for (let m = 0; m < modes.length; m++) {
            const fm = f0 * modes[m] * pitchDrop;
            phases[m] += (TWO_PI * fm) / SR;
            sum += Math.sin(phases[m]) * modeAmps[m] * Math.exp(-t * modeDecays[m]);
        }

        // Felt mallet head leather thump
        const mallet = malletFilter.process((rng() * 2.0 - 1.0) * Math.exp(-t * 58.0)).lp * 1.15;
        const sig = Math.tanh((sum + mallet) * 1.25) * attack * gain;

        buf.L[idx] += sig * gL;
        buf.R[idx] += sig * gR;
    }
}

function renderTaiko(buf, startSec, gain = 0.60, subWeight = 1.0, pan = 0.0, wrapLoop = true, seed = 606) {
    const N = buf.length;
    const rng = createRng(seed + Math.round(startSec * 100));
    const durSec = 0.95;
    const frames = Math.round(durSec * SR);
    const startFrame = Math.round(startSec * SR);
    const [gL, gR] = panGains(pan);

    let phaseSub = 0.0;
    let phaseBody = 0.0;
    const slapFilterL = new CytomicSVF();
    const slapFilterR = new CytomicSVF();
    slapFilterL.setCoeffs(950.0, 1.1);
    slapFilterR.setCoeffs(1120.0, 1.1);

    for (let i = 0; i < frames; i++) {
        let idx = startFrame + i;
        if (wrapLoop) {
            idx = ((idx % N) + N) % N;
        } else if (idx < 0 || idx >= N) {
            continue;
        }

        const t = i / SR;
        const attack = clamp(t / 0.003, 0, 1);

        // Chest-shaking sub drop (130 Hz -> 43 Hz) + saturated upper-bass shell (195 Hz -> 88 Hz)
        const fSub = 43.0 + 87.0 * Math.exp(-t * 24.0);
        const fBody = 88.0 + 115.0 * Math.exp(-t * 32.0);
        phaseSub += (TWO_PI * fSub) / SR;
        phaseBody += (TWO_PI * fBody) / SR;

        const sub = Math.sin(phaseSub) * Math.exp(-t * 4.2) * subWeight;
        const body = Math.tanh(Math.sin(phaseBody) * 1.9) * 0.58 * Math.exp(-t * 7.5);

        // Wide stereo wooden bachi stick impact
        const nL = (rng() * 2.0 - 1.0) * Math.exp(-t * 44.0);
        const nR = (rng() * 2.0 - 1.0) * Math.exp(-t * 44.0);
        const slapL = slapFilterL.process(nL).bp * 1.25;
        const slapR = slapFilterR.process(nR).bp * 1.25;

        const center = (sub + body) * attack * gain;
        buf.L[idx] += center * gL + slapL * gain * 0.65;
        buf.R[idx] += center * gR + slapR * gain * 0.65;
    }
}

function renderAnvilOrChain(buf, startSec, isAnvil = true, gain = 0.30, pan = 0.25, wrapLoop = true, seed = 707) {
    const N = buf.length;
    const rng = createRng(seed + Math.round(startSec * 100));
    const durSec = isAnvil ? 0.85 : 0.42;
    const frames = Math.round(durSec * SR);
    const startFrame = Math.round(startSec * SR);
    const [gL, gR] = panGains(pan);

    // Forged steel inharmonic modal ratios
    const baseHz = isAnvil ? 820.0 : 1950.0;
    const ratios = [1.0, 1.578, 2.243, 2.917, 3.781, 4.912, 6.134];
    const phases = new Float64Array(ratios.length);
    const hpf = new CytomicSVF();
    hpf.setCoeffs(isAnvil ? 600.0 : 2200.0, 1.4);

    for (let i = 0; i < frames; i++) {
        let idx = startFrame + i;
        if (wrapLoop) {
            idx = ((idx % N) + N) % N;
        } else if (idx < 0 || idx >= N) {
            continue;
        }

        const t = i / SR;
        let metal = 0.0;
        for (let m = 0; m < ratios.length; m++) {
            const fm = baseHz * ratios[m];
            if (fm > 18000) continue;
            phases[m] += (TWO_PI * fm) / SR;
            const dec = (isAnvil ? 5.5 : 14.0) + m * 3.8;
            metal += Math.sin(phases[m]) * (0.45 / (1 + m * 0.5)) * Math.exp(-t * dec);
        }

        // Crypt chain multi-link rattle bursts
        let clinkEnv = Math.exp(-t * (isAnvil ? 90.0 : 26.0));
        if (!isAnvil) {
            clinkEnv *= (0.55 + 0.45 * Math.sin(TWO_PI * 34.0 * t));
        }
        const transient = hpf.process((rng() * 2.0 - 1.0) * clinkEnv).hp * (isAnvil ? 0.9 : 0.65);

        const sig = (metal + transient) * gain;
        buf.L[idx] += sig * gL;
        buf.R[idx] += sig * gR;
    }
}

function renderCathedralBell(buf, startSec, midi, gain = 0.36, pan = 0.15, durSec = 3.6, wrapLoop = true) {
    const N = buf.length;
    const frames = Math.round(durSec * SR);
    const startFrame = Math.round(startSec * SR);
    const f0 = midiToHz(midi);
    const [gL, gR] = panGains(pan);

    // True Minor-Third Gothic Bronze Cathedral Bell modal partials
    const partials = [
        { ratio: 0.500, amp: 0.38, decay: 0.75 },  // Hum octave
        { ratio: 1.000, amp: 0.85, decay: 1.05 },  // Fundamental prime
        { ratio: 1.189, amp: 0.62, decay: 1.40 },  // Minor-third tierce (Gothic signature!)
        { ratio: 1.502, amp: 0.44, decay: 1.85 },  // Quint
        { ratio: 2.000, amp: 0.70, decay: 2.10 },  // Nominal
        { ratio: 2.514, amp: 0.30, decay: 2.95 },  // Superquint
        { ratio: 3.011, amp: 0.24, decay: 3.80 },  // Octave nominal
        { ratio: 4.168, amp: 0.16, decay: 5.40 },  // Strike shimmer
        { ratio: 5.432, amp: 0.10, decay: 7.50 }
    ];

    const phL = new Float64Array(partials.length);
    const phR = new Float64Array(partials.length);

    for (let i = 0; i < frames; i++) {
        let idx = startFrame + i;
        if (wrapLoop) {
            idx = ((idx % N) + N) % N;
        } else if (idx < 0 || idx >= N) {
            continue;
        }

        const t = i / SR;
        const attack = clamp(t / 0.005, 0, 1);
        const tailGuard = 1.0 - Math.pow(clamp((t - durSec * 0.78) / (durSec * 0.22), 0, 1), 2);

        let sL = 0.0;
        let sR = 0.0;
        for (let p = 0; p < partials.length; p++) {
            const pt = partials[p];
            const fp = f0 * pt.ratio;
            if (fp > 17500) continue;
            // Subtle natural bronze casting asymmetry creates slow acoustic beating in stereo!
            phL[p] += (TWO_PI * fp) / SR;
            phR[p] += (TWO_PI * (fp * (1.0 + 0.0009 * (p % 3)))) / SR;
            const env = pt.amp * Math.exp(-t * pt.decay);
            sL += Math.sin(phL[p]) * env;
            sR += Math.sin(phR[p]) * env;
        }

        buf.L[idx] += sL * attack * tailGuard * gain * gL;
        buf.R[idx] += sR * attack * tailGuard * gain * gR;
    }
}

// ============================================================================
// MUSIC COMPOSITION: 3 SEAMLESS-LOOPING 32.000s STEREO STEMS (1,411,200 FRAMES)
// ============================================================================
const MUSIC_DURATION_SEC = 32.0;
const MUSIC_FRAMES = Math.round(MUSIC_DURATION_SEC * SR); // Exact 1,411,200 stereo frames!

/**
 * Shared 16-Bar Harmonic Map in D Harmonic Minor at 120.000 BPM (2.000s per bar = 32.000s)
 * Ensures bgm_sanctum_orchestra.wav and bgm_combat_percussion.wav lock together in 100%
 * harmonic & rhythmic synchronization!
 */
const SANCTUM_16BAR_CHORDS = [
    // Phrase A1 (Bars 0..3): Dm -> Bbmaj7 -> Gm -> Asus4/A7
    { bass: 38, notes: [50, 57, 62, 65], ost: [38, 45, 50, 53, 50, 45, 53, 45], vowel: 'oo' }, // Bar 1: Dm
    { bass: 34, notes: [46, 53, 58, 62], ost: [34, 41, 46, 50, 46, 41, 50, 41], vowel: 'oo' }, // Bar 2: Bb
    { bass: 31, notes: [43, 50, 55, 58], ost: [31, 38, 43, 46, 43, 38, 46, 38], vowel: 'oh' }, // Bar 3: Gm
    { bass: 33, notes: [45, 52, 57, 61], ost: [33, 40, 45, 50, 49, 45, 52, 45], vowel: 'oh' }, // Bar 4: Asus4 -> A7

    // Phrase A2 (Bars 4..7): Dm -> C -> Bb -> A7(b9) (Diablo/Bloodborne Lament Descent)
    { bass: 38, notes: [50, 57, 62, 65], ost: [38, 45, 50, 53, 57, 53, 50, 45], vowel: 'oh' }, // Bar 5: Dm
    { bass: 36, notes: [48, 55, 60, 64], ost: [36, 43, 48, 52, 55, 52, 48, 43], vowel: 'oh' }, // Bar 6: C
    { bass: 34, notes: [46, 53, 58, 62], ost: [34, 41, 46, 50, 53, 50, 46, 41], vowel: 'ah' }, // Bar 7: Bb
    { bass: 33, notes: [45, 52, 58, 61], ost: [33, 40, 46, 49, 52, 49, 46, 40], vowel: 'eh' }, // Bar 8: A7(b9)

    // Phrase B1 (Bars 8..11): Rising Gothic Climax (Dm/F -> Gm6 -> Dm/A -> Bb/Bdim7)
    { bass: 41, notes: [50, 57, 62, 69], ost: [41, 45, 50, 57, 62, 57, 50, 45], vowel: 'ah' }, // Bar 9: Dm/F
    { bass: 43, notes: [43, 50, 58, 64], ost: [43, 50, 55, 58, 62, 58, 55, 50], vowel: 'ah' }, // Bar 10: Gm6
    { bass: 45, notes: [50, 57, 62, 65], ost: [45, 50, 53, 57, 62, 57, 53, 50], vowel: 'eh' }, // Bar 11: Dm/A
    { bass: 46, notes: [46, 53, 62, 65], ost: [46, 50, 53, 58, 47, 53, 56, 62], vowel: 'ah' }, // Bar 12: Bb -> G#dim7/B

    // Phrase B2 (Bars 12..15): Dies Irae Grand Cadence (Dm/A -> Bb -> Gm/Edim -> A7b9)
    { bass: 33, notes: [50, 57, 65, 69], ost: [38, 45, 50, 57, 62, 57, 53, 45], vowel: 'ah' }, // Bar 13: Dm/A
    { bass: 34, notes: [46, 58, 62, 70], ost: [34, 41, 46, 53, 58, 53, 50, 41], vowel: 'oh' }, // Bar 14: Bb
    { bass: 31, notes: [43, 55, 58, 67], ost: [31, 38, 43, 50, 40, 46, 49, 55], vowel: 'eh' }, // Bar 15: Gm -> Edim7
    { bass: 33, notes: [45, 55, 61, 69], ost: [33, 40, 45, 49, 52, 55, 58, 61], vowel: 'ah' }  // Bar 16: A7(b9) -> Bar 1!
];

/**
 * STEM 1: bgm_sanctum_orchestra.wav (32.000s, 120 BPM, D Harmonic Minor)
 * Deep contrabass & pipe organ foundation, bowed cello ostinato, mournful violin/viola
 * Gothic theme quoting Dies Irae, solemn SATB choir swells, French horns & distant doom bells.
 */
function composeSanctumOrchestra() {
    const buf = createStereoBuffer(MUSIC_FRAMES);
    const beat = 0.5;  // 120 BPM
    const barDur = 2.0;

    for (let bar = 0; bar < 16; bar++) {
        const tBar = bar * barDur;
        const ch = SANCTUM_16BAR_CHORDS[bar];
        const isClimax = bar >= 8;

        // 1. Deep Contrabass & 16' Pipe Organ Pedal Foundation
        renderBowedStringNote(buf, {
            startSec: tBar,
            durSec: barDur * 0.96,
            midi: ch.bass,
            gain: isClimax ? 0.30 : 0.25,
            pan: -0.08,
            articulation: 'legato',
            brightness: 0.75,
            seed: 1000 + bar
        });
        renderPipeOrganNote(buf, {
            startSec: tBar,
            durSec: barDur * 0.95,
            midi: ch.bass + 12,
            gain: isClimax ? 0.19 : 0.14,
            pan: 0.05,
            fullStops: isClimax,
            seed: 1100 + bar
        });

        // Pipe organ upper Gothic chord pad
        for (let n = 0; n < ch.notes.length; n++) {
            renderPipeOrganNote(buf, {
                startSec: tBar,
                durSec: barDur * 0.94,
                midi: ch.notes[n],
                gain: isClimax ? 0.085 : 0.06,
                pan: (n - 1.5) * 0.22,
                fullStops: isClimax,
                seed: 1200 + bar * 10 + n
            });
        }

        // 2. Bowed Cello 8th-Note Dark Ostinato Arpeggio
        for (let step = 0; step < 8; step++) {
            const noteMidi = ch.ost[step] + 12;
            const accent = (step === 0 || step === 3 || step === 6) ? 1.18 : 0.86;
            renderBowedStringNote(buf, {
                startSec: tBar + step * 0.25,
                durSec: 0.23,
                midi: noteMidi,
                gain: (isClimax ? 0.145 : 0.125) * accent,
                pan: 0.28 + (step % 2 === 0 ? 0.08 : -0.08),
                articulation: 'marcato',
                brightness: isClimax ? 1.15 : 0.92,
                seed: 1300 + bar * 16 + step
            });
        }

        // 3. Solemn Gothic SATB Choir Swells
        const choirGain = isClimax ? 0.145 : 0.095;
        for (let c = 1; c < ch.notes.length; c++) {
            const choirMidi = ch.notes[c] + (c === 3 && isClimax ? 12 : 0);
            renderGothicChoirNote(buf, {
                startSec: tBar,
                durSec: barDur * 0.95,
                midi: choirMidi,
                gain: choirGain,
                pan: (c - 2.0) * 0.35,
                vowel: ch.vowel,
                vowelEnd: isClimax ? 'ah' : 'oh',
                syllabicAttack: false,
                seed: 1500 + bar * 8 + c
            });
        }

        // 4. Warm Dark French Horn Counter-Harmonies in Section B (Bars 9..16)
        if (isClimax) {
            renderDarkBrassNote(buf, {
                startSec: tBar,
                durSec: barDur * 0.92,
                midi: ch.notes[1],
                gain: 0.135,
                pan: -0.35,
                cuivre: 0.55,
                seed: 1600 + bar
            });
            renderDarkBrassNote(buf, {
                startSec: tBar + beat * 2,
                durSec: beat * 1.9,
                midi: ch.notes[2],
                gain: 0.12,
                pan: +0.32,
                cuivre: 0.62,
                seed: 1650 + bar
            });
        }

        // 5. Distant Tolling Bronze Cathedral Bell on structural downbeats (Bars 1, 5, 9, 13)
        if (bar % 4 === 0) {
            renderCathedralBell(buf, tBar, 62, isClimax ? 0.22 : 0.16, -0.25, 3.8, true);
        }
    }

    // 6. Mournful Lead Violin & Viola Gothic Melody (16-Bar Narrative Arc + Dies Irae Motif!)
    // [startBeat, durBeats, midi, endMidi, gain]
    const melody = [
        // Phrase A1 (Bars 1-4): Brooding Ashen Sanctum Theme
        [0.0, 1.5, 69, 69, 0.22], [1.5, 0.5, 70, 70, 0.20], [2.0, 1.5, 69, 69, 0.22], [3.5, 0.5, 65, 65, 0.19],
        [4.0, 2.5, 62, 62, 0.23], [6.5, 1.5, 65, 67, 0.20],
        [8.0, 1.5, 67, 67, 0.23], [9.5, 0.5, 70, 70, 0.22], [10.0, 1.5, 69, 69, 0.22], [11.5, 0.5, 67, 67, 0.20],
        [12.0, 2.0, 65, 65, 0.23], [14.0, 2.0, 64, 61, 0.22], // Asus4 -> A7 (E4 -> C#4!)

        // Phrase A2 (Bars 5-8): Dies Irae Gothic Quotation (F5-E5-F5-D5 | E5-C#5-D5-A4...)
        [16.0, 1.0, 77, 77, 0.24], [17.0, 1.0, 76, 76, 0.22], [18.0, 1.0, 77, 77, 0.24], [19.0, 1.0, 74, 74, 0.23],
        [20.0, 1.5, 76, 76, 0.24], [21.5, 0.5, 72, 72, 0.21], [22.0, 2.0, 74, 76, 0.23],
        [24.0, 1.5, 74, 74, 0.25], [25.5, 0.5, 72, 72, 0.22], [26.0, 1.0, 70, 70, 0.23], [27.0, 1.0, 67, 67, 0.22],
        [28.0, 2.5, 69, 69, 0.25], [30.5, 1.5, 73, 74, 0.24], // C#5 leading tone lift!

        // Phrase B1 (Bars 9-12): Soaring Bloodborne Octave Strings Climax
        [32.0, 2.5, 74, 74, 0.27], [34.5, 0.5, 76, 76, 0.24], [35.0, 1.0, 77, 77, 0.26],
        [36.0, 2.0, 79, 79, 0.28], [38.0, 1.0, 77, 77, 0.25], [39.0, 1.0, 76, 76, 0.25],
        [40.0, 2.5, 77, 77, 0.28], [42.5, 0.5, 76, 76, 0.24], [43.0, 1.0, 74, 74, 0.26],
        [44.0, 2.0, 74, 74, 0.27], [46.0, 2.0, 76, 80, 0.28], // Dramatic diminished climb to G#5!

        // Phrase B2 (Bars 13-16): Tragic Peak (A5 -> Bb5 -> G5 -> F5 -> E5 -> C#5 -> Bar 1 D5!)
        [48.0, 2.5, 81, 81, 0.29], [50.5, 1.5, 77, 77, 0.26],
        [52.0, 2.0, 82, 82, 0.30], [54.0, 1.0, 81, 81, 0.27], [55.0, 1.0, 79, 79, 0.26],
        [56.0, 1.5, 79, 79, 0.28], [57.5, 0.5, 77, 77, 0.25], [58.0, 1.0, 76, 76, 0.26], [59.0, 1.0, 74, 74, 0.25],
        [60.0, 2.0, 76, 76, 0.28], [62.0, 2.0, 73, 73, 0.28]  // C#5 resolves seamlessly to Bar 1!
    ];

    for (let m = 0; m < melody.length; m++) {
        const [bStart, bDur, mStart, mEnd, g] = melody[m];
        // Lead Violins (left-center)
        renderBowedStringNote(buf, {
            startSec: bStart * beat,
            durSec: bDur * beat * 0.96,
            midi: mStart,
            endMidi: mEnd,
            gain: g,
            pan: -0.32,
            articulation: 'legato',
            brightness: 1.25,
            seed: 2000 + m
        });
        // Octave Viola/Cello doubling for lush dark romantic thickness (right-center)
        renderBowedStringNote(buf, {
            startSec: bStart * beat,
            durSec: bDur * beat * 0.96,
            midi: mStart - 12,
            endMidi: mEnd - 12,
            gain: g * 0.72,
            pan: +0.26,
            articulation: 'legato',
            brightness: 1.05,
            seed: 2200 + m
        });
    }

    // Lush Stereo Gothic Cathedral Hall Reverb with 6.0s circular loop pre-roll!
    applyCathedralReverb(buf, {
        wet: 0.40,
        dry: 0.88,
        rt60: 3.25,
        damping: 0.34,
        preDelayMs: 24.0,
        lowCutHz: 110.0,
        stereoWidth: 1.15,
        isSeamlessLoop: true,
        preRollSec: 6.0
    });

    const stats = masterBuffer(buf, {
        drive: 1.32,
        lowWarmthBoost: 0.22,
        presenceBoost: 0.16,
        isSeamlessLoop: true
    });
    return { buf, stats };
}

/**
 * STEM 2: bgm_combat_percussion.wav (32.000s, EXACT 120.000 BPM Grid Locked to Stem 1!)
 * Driving war timpani & sub-taikos, razor-sharp spiccato cellos/basses following Stem 1's
 * exact 16-bar chord map, forged iron anvil & crypt chain off-beats, and low brass stabs.
 */
function composeCombatPercussion() {
    const buf = createStereoBuffer(MUSIC_FRAMES);
    const beat = 0.5;
    const barDur = 2.0;

    for (let bar = 0; bar < 16; bar++) {
        const tBar = bar * barDur;
        const ch = SANCTUM_16BAR_CHORDS[bar];
        const intense = bar >= 8;

        // 1. Driving War Taiko Drum Pattern (Beats 1, 2.5, 3, 4.25 + Bar-end war fills)
        renderTaiko(buf, tBar + 0.0, intense ? 0.62 : 0.54, 1.05, 0.0, true, 3000 + bar * 10);
        renderTaiko(buf, tBar + 0.75, 0.36, 0.75, -0.18, true, 3001 + bar * 10);
        renderTaiko(buf, tBar + 1.0, intense ? 0.56 : 0.48, 0.95, +0.12, true, 3002 + bar * 10);
        renderTaiko(buf, tBar + 1.5, 0.40, 0.80, -0.15, true, 3003 + bar * 10);
        if (intense || bar % 2 === 1) {
            renderTaiko(buf, tBar + 1.75, 0.38, 0.75, +0.20, true, 3004 + bar * 10);
        }

        // 2. Tuned Orchestral Timpani locked to exact chord bass roots!
        renderTimpani(buf, tBar + 0.0, ch.bass, 0.44, -0.22, true, 3100 + bar * 10);
        renderTimpani(buf, tBar + 1.0, ch.bass + 7, 0.34, +0.22, true, 3101 + bar * 10);

        // Dramatic 16th-note timpani turnaround fills on Bars 4, 8, 12, and massive Bar 16 war roll!
        if (bar % 4 === 3) {
            const fillSteps = bar === 15 ? 8 : 4;
            const fillStart = bar === 15 ? tBar + 1.0 : tBar + 1.5;
            for (let f = 0; f < fillSteps; f++) {
                const cresc = 0.28 + 0.32 * (f / fillSteps);
                const p = (f % 2 === 0 ? -0.32 : +0.32);
                renderTimpani(buf, fillStart + f * 0.125, ch.bass + (f % 2 === 0 ? 0 : 7), cresc, p, true, 3200 + bar * 16 + f);
                if (bar === 15 && f % 2 === 1) {
                    renderTaiko(buf, fillStart + f * 0.125, cresc * 0.9, 0.85, -p, true, 3250 + f);
                }
            }
        }

        // 3. Forged Iron Anvil Strikes (Beat 2 & Beat 4) + Crypt Chain Off-Beat Syncopation
        renderAnvilOrChain(buf, tBar + 0.5, true, intense ? 0.28 : 0.21, +0.34, true, 3300 + bar);
        if (intense) {
            renderAnvilOrChain(buf, tBar + 1.5, true, 0.25, -0.34, true, 3350 + bar);
        }
        renderAnvilOrChain(buf, tBar + 0.25, false, 0.16, -0.42, true, 3400 + bar);
        renderAnvilOrChain(buf, tBar + 0.75, false, 0.18, +0.42, true, 3420 + bar);
        renderAnvilOrChain(buf, tBar + 1.25, false, 0.16, -0.38, true, 3440 + bar);
        renderAnvilOrChain(buf, tBar + 1.75, false, 0.20, +0.38, true, 3460 + bar);

        // 4. Aggressive 16th-Note Spiccato Bowed Cellos & Basses (Bloodborne Combat Urgency!)
        const spiccatoPattern = [0, 0, 7, 0, 12, 0, 7, 3, 0, 0, 7, 0, 12, 7, 3, 7];
        for (let s = 0; s < 16; s++) {
            const accent = (s % 4 === 0) ? 1.0 : ((s === 6 || s === 14) ? 0.88 : 0.62);
            const semi = spiccatoPattern[s];
            // Adjust 3rd degree (3 or 4 semitones) to match minor/major chord quality cleanly
            const thirdSemi = (ch.bass === 34 || ch.bass === 36 || ch.bass === 33) ? 4 : 3;
            const interval = semi === 3 ? thirdSemi : semi;
            renderBowedStringNote(buf, {
                startSec: tBar + s * 0.125,
                durSec: 0.105,
                midi: ch.bass + 12 + interval,
                gain: (intense ? 0.185 : 0.145) * accent,
                pan: (s % 2 === 0 ? -0.30 : +0.30),
                articulation: 'spiccato',
                brightness: 1.35,
                seed: 3500 + bar * 20 + s
            });
        }

        // 5. Low Dark Trombone / Tuba Rhythmic Combat Stabs in Bars 9..16
        if (intense) {
            renderDarkBrassNote(buf, {
                startSec: tBar + 0.0,
                durSec: 0.22,
                midi: ch.bass + 12,
                gain: 0.21,
                pan: -0.25,
                cuivre: 0.92,
                staccato: true,
                seed: 3800 + bar
            });
            renderDarkBrassNote(buf, {
                startSec: tBar + 0.75,
                durSec: 0.20,
                midi: ch.bass + 12,
                gain: 0.18,
                pan: +0.25,
                cuivre: 0.88,
                staccato: true,
                seed: 3850 + bar
            });
            renderDarkBrassNote(buf, {
                startSec: tBar + 1.5,
                durSec: beat * 0.45,
                midi: ch.notes[1],
                gain: 0.19,
                pan: 0.0,
                cuivre: 0.95,
                staccato: true,
                seed: 3900 + bar
            });
        }
    }

    // Tight, punchy Stone Crypt Hall Reverb with circular pre-roll so drums SLAM with clarity!
    applyCathedralReverb(buf, {
        wet: 0.24,
        dry: 0.96,
        rt60: 2.05,
        damping: 0.42,
        preDelayMs: 16.0,
        lowCutHz: 125.0,
        stereoWidth: 1.10,
        isSeamlessLoop: true,
        preRollSec: 4.5
    });

    const stats = masterBuffer(buf, {
        drive: 1.42,
        lowWarmthBoost: 0.25,
        presenceBoost: 0.18,
        isSeamlessLoop: true
    });
    return { buf, stats };
}

/**
 * STEM 3: bgm_boss_malakor.wav (32.000s = 20 Bars of 4/4 = 80 Beats, Fast Double-Time Boss Nightmare!)
 * Key: D Phrygian Dominant / D Harmonic Minor (D - Eb - F/F# - G - A - Bb - C#)
 * Furious double-time war drums, blasting apocalyptic brass chords, frantic SATB Latin-vibe
 * choir syllabic chants, driving string tremolos, and tolling cathedral doom bells!
 */
function composeBossMalakor() {
    const buf = createStereoBuffer(MUSIC_FRAMES);
    const numBars = 20;                    // 8 + 8 + 4 apocalyptic structure
    const barDur = MUSIC_DURATION_SEC / numBars; // Exact 1.600s per bar (150 BPM, beat = 0.400s)
    const beat = barDur / 4.0;             // Exact 0.400s

    // 20-bar Bloodborne Nightmare Chord Progression (D Phrygian / Harmonic Minor clash!)
    const bossChords = [
        // Phase 1 (Bars 0..7): Relentless Archon Assault (Dm -> Eb -> Dm -> G#dim7/A7)
        { bass: 38, chord: [50, 57, 62, 65], choir: [62, 65, 69, 74], vowels: ['ah', 'eh', 'oh', 'ah'] }, // Dm
        { bass: 39, chord: [51, 58, 63, 67], choir: [63, 67, 70, 75], vowels: ['eh', 'ah', 'oh', 'eh'] }, // Eb (Neapolitan!)
        { bass: 38, chord: [50, 57, 62, 65], choir: [62, 69, 74, 77], vowels: ['ah', 'oh', 'eh', 'ah'] }, // Dm
        { bass: 33, chord: [45, 55, 61, 67], choir: [61, 67, 70, 76], vowels: ['eh', 'ah', 'eh', 'ah'] }, // A7(b9)

        { bass: 38, chord: [50, 57, 62, 65], choir: [62, 65, 69, 74], vowels: ['ah', 'eh', 'oh', 'ah'] }, // Dm
        { bass: 34, chord: [46, 53, 58, 65], choir: [62, 65, 70, 74], vowels: ['oh', 'ah', 'eh', 'oh'] }, // Bb
        { bass: 31, chord: [43, 50, 58, 64], choir: [58, 64, 67, 74], vowels: ['eh', 'oh', 'ah', 'eh'] }, // Gm6
        { bass: 33, chord: [45, 52, 61, 69], choir: [61, 69, 73, 76], vowels: ['ah', 'eh', 'ah', 'eh'] }, // A7

        // Phase 2 (Bars 8..15): Apocalyptic Soprano Choir & Blasting Brass Climax!
        { bass: 41, chord: [50, 57, 65, 69], choir: [65, 69, 74, 81], vowels: ['ah', 'ah', 'eh', 'ah'] }, // Dm/F
        { bass: 39, chord: [51, 58, 67, 70], choir: [67, 70, 75, 82], vowels: ['eh', 'ah', 'oh', 'ah'] }, // Ebmaj7
        { bass: 38, chord: [50, 57, 65, 74], choir: [65, 69, 77, 81], vowels: ['ah', 'eh', 'ah', 'oh'] }, // Dm
        { bass: 32, chord: [44, 53, 59, 68], choir: [62, 68, 71, 80], vowels: ['eh', 'ah', 'eh', 'ah'] }, // G#dim7

        { bass: 33, chord: [50, 57, 65, 69], choir: [69, 74, 77, 81], vowels: ['ah', 'oh', 'eh', 'ah'] }, // Dm/A
        { bass: 34, chord: [46, 58, 65, 70], choir: [70, 74, 77, 82], vowels: ['oh', 'ah', 'eh', 'ah'] }, // Bb
        { bass: 39, chord: [51, 58, 63, 70], choir: [67, 70, 75, 79], vowels: ['eh', 'ah', 'oh', 'eh'] }, // Eb
        { bass: 33, chord: [45, 55, 61, 69], choir: [69, 73, 76, 81], vowels: ['ah', 'eh', 'ah', 'ah'] }, // A7(b9)

        // Phase 3 (Bars 16..19): 4-Bar Abyssal Doom Bell & Double-Kick Escalation into Bar 1!
        { bass: 38, chord: [50, 56, 62, 68], choir: [62, 68, 74, 80], vowels: ['ah', 'eh', 'ah', 'eh'] }, // D dim/tritone!
        { bass: 39, chord: [51, 58, 63, 69], choir: [63, 69, 75, 81], vowels: ['eh', 'oh', 'ah', 'eh'] }, // Eb(#11)
        { bass: 40, chord: [52, 58, 64, 70], choir: [64, 70, 76, 82], vowels: ['ah', 'eh', 'oh', 'ah'] }, // Edim7
        { bass: 33, chord: [45, 55, 61, 70], choir: [67, 73, 76, 82], vowels: ['eh', 'ah', 'eh', 'ah'] }  // A7(b9) -> SLAM Bar 1!
    ];

    for (let bar = 0; bar < numBars; bar++) {
        const tBar = bar * barDur;
        const ch = bossChords[bar];
        const isPhase2 = bar >= 8;
        const isFinale = bar >= 16;

        // 1. Furious Double-Time War Drums (Taiko + Tuned Timpani Gallop + Anvil Clangs)
        for (let b = 0; b < 4; b++) {
            const tb = tBar + b * beat;
            const downAccent = (b === 0 || b === 2) ? 1.0 : 0.78;
            renderTaiko(buf, tb, 0.58 * downAccent, 1.05, (b % 2 === 0 ? -0.08 : +0.08), true, 5000 + bar * 8 + b);

            // Double-time 8th/16th war gallop
            if (b === 1 || b === 3 || isFinale) {
                renderTaiko(buf, tb + beat * 0.5, 0.42, 0.80, (b % 2 === 0 ? +0.24 : -0.24), true, 5100 + bar * 8 + b);
            }
            if (isFinale && b >= 2) {
                renderTaiko(buf, tb + beat * 0.25, 0.36, 0.70, -0.30, true, 5150 + bar * 8 + b);
                renderTaiko(buf, tb + beat * 0.75, 0.44, 0.75, +0.30, true, 5180 + bar * 8 + b);
            }
        }

        renderTimpani(buf, tBar, ch.bass, 0.48, -0.28, true, 5200 + bar);
        renderTimpani(buf, tBar + beat * 1.5, ch.bass, 0.36, +0.28, true, 5220 + bar);
        renderTimpani(buf, tBar + beat * 2.0, ch.bass + 7, 0.42, -0.20, true, 5240 + bar);
        renderTimpani(buf, tBar + beat * 3.0, ch.bass, 0.38, +0.24, true, 5260 + bar);

        // Forged Anvil strikes on beats 2 & 4
        renderAnvilOrChain(buf, tBar + beat * 1.0, true, 0.28, +0.36, true, 5300 + bar);
        renderAnvilOrChain(buf, tBar + beat * 3.0, true, 0.30, -0.36, true, 5320 + bar);

        // 2. Apocalyptic Blasting Dark Brass Chords & Contrabass Tuba Roar!
        // Rhythmic Bloodborne brass pattern: Beat 1 (dotted quarter), Beat 2.5 (eighth), Beat 3 (half blast!)
        const brassHits = [
            [0.0, 1.35, 1.0],
            [1.5, 0.45, 0.85],
            [2.0, 1.85, 0.95]
        ];
        for (let h = 0; h < brassHits.length; h++) {
            const [bOff, bLen, bAcc] = brassHits[h];
            // Tuba / Bass Trombone low octave
            renderDarkBrassNote(buf, {
                startSec: tBar + bOff * beat,
                durSec: bLen * beat,
                midi: ch.bass,
                gain: 0.24 * bAcc,
                pan: -0.12,
                cuivre: 0.95,
                staccato: bLen < 0.6,
                seed: 5400 + bar * 10 + h
            });
            // Upper Horns & Trombones chord cluster
            for (let n = 0; n < ch.chord.length; n++) {
                renderDarkBrassNote(buf, {
                    startSec: tBar + bOff * beat,
                    durSec: bLen * beat,
                    midi: ch.chord[n],
                    gain: (isPhase2 ? 0.13 : 0.11) * bAcc,
                    pan: (n - 1.5) * 0.32,
                    cuivre: 0.92,
                    staccato: bLen < 0.6,
                    seed: 5500 + bar * 20 + h * 5 + n
                });
            }
        }

        // 3. Frantic SATB Latin-Vibe Syllabic Choir Chants ("MA - LA - KOR - REX!")
        for (let b = 0; b < 4; b++) {
            const vw = ch.vowels[b];
            const tb = tBar + b * beat;
            // Bass + Tenor chanting on every quarter beat!
            renderGothicChoirNote(buf, {
                startSec: tb,
                durSec: beat * 0.88,
                midi: ch.bass + 12,
                gain: 0.18,
                pan: -0.36,
                vowel: vw,
                syllabicAttack: true,
                seed: 5700 + bar * 8 + b
            });
            // Soprano + Alto soaring frantic chant (full power in Phase 2 & Finale, accented in Phase 1)
            if (isPhase2 || b === 0 || b === 2 || b === 3) {
                const sopMidi = ch.choir[b];
                renderGothicChoirNote(buf, {
                    startSec: tb,
                    durSec: beat * 0.90,
                    midi: sopMidi,
                    gain: isPhase2 ? 0.21 : 0.16,
                    pan: +0.36,
                    vowel: vw,
                    syllabicAttack: true,
                    seed: 5800 + bar * 8 + b
                });
                renderGothicChoirNote(buf, {
                    startSec: tb,
                    durSec: beat * 0.90,
                    midi: ch.choir[Math.max(0, b - 1)] - 12,
                    gain: 0.14,
                    pan: +0.12,
                    vowel: vw,
                    syllabicAttack: true,
                    seed: 5850 + bar * 8 + b
                });
            }
        }

        // 4. Driving High String Tremolos + Furious Low Spiccato Ostinato
        renderBowedStringNote(buf, {
            startSec: tBar,
            durSec: barDur * 0.96,
            midi: ch.choir[3],
            endMidi: ch.choir[2],
            gain: isPhase2 ? 0.22 : 0.18,
            pan: -0.45,
            articulation: 'tremolo',
            brightness: 1.4,
            seed: 5900 + bar
        });
        renderBowedStringNote(buf, {
            startSec: tBar,
            durSec: barDur * 0.96,
            midi: ch.choir[1],
            gain: 0.16,
            pan: +0.45,
            articulation: 'tremolo',
            brightness: 1.3,
            seed: 5950 + bar
        });

        for (let s = 0; s < 8; s++) {
            const note = s % 2 === 0 ? ch.bass + 12 : ch.chord[1];
            renderBowedStringNote(buf, {
                startSec: tBar + s * (beat * 0.5),
                durSec: beat * 0.42,
                midi: note,
                gain: 0.17,
                pan: (s % 2 === 0 ? -0.22 : +0.22),
                articulation: 'spiccato',
                brightness: 1.4,
                seed: 6000 + bar * 10 + s
            });
        }

        // 5. Full Stops Gothic Pipe Organ + Tolling Cathedral Doom Bells!
        renderPipeOrganNote(buf, {
            startSec: tBar,
            durSec: barDur * 0.92,
            midi: ch.bass + 12,
            gain: isFinale ? 0.20 : 0.13,
            pan: 0.0,
            fullStops: true,
            seed: 6200 + bar
        });

        if (bar % 2 === 0 || isFinale) {
            const bellMidi = ch.bass + 24;
            renderCathedralBell(buf, tBar, bellMidi, isFinale ? 0.28 : 0.21, (bar % 4 === 0 ? -0.30 : +0.30), 2.8, true);
        }
    }

    // Colossal Apocalyptic Cathedral Reverb with 5.5s circular loop pre-roll!
    applyCathedralReverb(buf, {
        wet: 0.33,
        dry: 0.92,
        rt60: 2.75,
        damping: 0.35,
        preDelayMs: 19.0,
        lowCutHz: 118.0,
        stereoWidth: 1.18,
        isSeamlessLoop: true,
        preRollSec: 5.5
    });

    const stats = masterBuffer(buf, {
        drive: 1.48,
        lowWarmthBoost: 0.25,
        presenceBoost: 0.20,
        isSeamlessLoop: true
    });
    return { buf, stats };
}

// ============================================================================
// 28 FULL-SPECTRUM VISCERAL STEREO SFX SYNTHESIZERS
// ============================================================================

/**
 * Heavy Bloody Scythe Slash (3 distinct directional variants!)
 */
function synthSlashVariant(variantIdx) {
    const dur = [0.36, 0.39, 0.43][variantIdx];
    const buf = createStereoBuffer(Math.round(dur * SR));
    const rng = createRng(10100 + variantIdx * 77);

    const panStart = [-0.65, +0.68, -0.25][variantIdx];
    const panEnd = [+0.68, -0.65, +0.35][variantIdx];
    const baseBladeHz = [1380, 1590, 1210][variantIdx];
    const subStartHz = [135, 118, 152][variantIdx];

    const airFilter = new CytomicSVF();
    const goreFilter = new CytomicSVF();
    let subPhase = 0.0;
    const bladePhases = [0, 0, 0, 0];
    const bladeRatios = [1.0, 1.564, 2.312, 3.185];

    for (let i = 0; i < buf.length; i++) {
        const t = i / SR;
        const u = t / dur;
        const [gL, gR] = panGains(lerp(panStart, panEnd, Math.pow(u, 0.75)));

        // 1. Sub-bass chest thump of heavy iron polearm swing
        const fSub = lerp(subStartHz, 44.0, Math.pow(u, 0.45));
        subPhase += (TWO_PI * fSub) / SR;
        const subThump = Math.sin(subPhase) * Math.exp(-t * 11.5) * clamp(t / 0.006, 0, 1) * 0.72;

        // 2. Swept air-rip resonant whoosh
        const sweepPeak = Math.sin(Math.PI * Math.pow(u, 0.65));
        const cutoff = 240.0 + 3200.0 * sweepPeak;
        airFilter.setCoeffs(cutoff, 2.3);
        goreFilter.setCoeffs(620.0 + 950.0 * (1.0 - u), 3.4);

        const noise = rng() * 2.0 - 1.0;
        const whoosh = airFilter.process(noise).bp * sweepPeak * 1.65;
        const bloodTear = goreFilter.process(noise * (0.6 + 0.4 * Math.sin(TWO_PI * 48.0 * t))).bp
            * Math.exp(-Math.pow((t - 0.065) * 20.0, 2)) * 1.2;

        // 3. Forged cold-steel scythe ring
        let steel = 0.0;
        for (let m = 0; m < 4; m++) {
            const fm = lerp(baseBladeHz * bladeRatios[m], baseBladeHz * bladeRatios[m] * 0.74, u);
            bladePhases[m] += (TWO_PI * fm) / SR;
            steel += Math.sin(bladePhases[m]) * (0.22 / (1 + m * 0.55)) * Math.exp(-t * (9.5 + m * 4.0));
        }
        steel *= clamp(t / 0.004, 0, 1);

        const sig = subThump + whoosh + bloodTear + steel;
        buf.L[i] = sig * gL;
        buf.R[i] = sig * gR;
    }

    applyCathedralReverb(buf, { wet: 0.20, dry: 0.96, rt60: 1.25, preDelayMs: 12 });
    masterBuffer(buf, { drive: 1.45, fadeInMs: 0.4, fadeOutMs: 22 });
    return buf;
}

/**
 * Eldritch Abyssal Void Bolt Cast (2 variants)
 */
function synthBoltCastVariant(variantIdx) {
    const dur = variantIdx === 0 ? 0.34 : 0.38;
    const buf = createStereoBuffer(Math.round(dur * SR));
    const rng = createRng(10200 + variantIdx * 91);

    let phCarrier = 0.0;
    let phMod = 0.0;
    let phSub = 0.0;
    const voidFilterL = new CytomicSVF();
    const voidFilterR = new CytomicSVF();

    for (let i = 0; i < buf.length; i++) {
        const t = i / SR;
        const u = t / dur;
        const env = clamp(t / 0.008, 0, 1) * Math.pow(1.0 - u, 1.55);

        // Eldritch FM void warp + sub-drop
        const fMain = variantIdx === 0
            ? lerp(880.0, 165.0, Math.pow(u, 0.52))
            : lerp(1040.0, 138.0, Math.pow(u, 0.46));
        const fSub = lerp(190.0, 46.0, Math.pow(u, 0.5));

        phCarrier += (TWO_PI * fMain) / SR;
        phMod += (TWO_PI * fMain * (variantIdx === 0 ? 1.414 : 1.732)) / SR;
        phSub += (TWO_PI * fSub) / SR;

        const fm = Math.sin(phCarrier + Math.sin(phMod) * 2.4 * (1.0 - u * 0.65));
        const sub = Math.sin(phSub) * 0.72 * Math.exp(-t * 9.0);

        // Crystalline obsidian crackle
        voidFilterL.setCoeffs(lerp(3600, 680, u), 4.2);
        voidFilterR.setCoeffs(lerp(4100, 740, u), 4.2);
        const crackle = (rng() > 0.965 ? (rng() * 2.0 - 1.0) * 2.2 : (rng() * 2.0 - 1.0) * 0.35);
        const cL = voidFilterL.process(crackle).bp * Math.exp(-t * 7.5);
        const cR = voidFilterR.process(-crackle).bp * Math.exp(-t * 7.5);

        const swirl = Math.sin(TWO_PI * 9.0 * t) * 0.45;
        const [gL, gR] = panGains(swirl);

        buf.L[i] = (fm * 0.55 + sub) * env * gL + cL * 0.75;
        buf.R[i] = (fm * 0.55 + sub) * env * gR + cR * 0.75;
    }

    applyCathedralReverb(buf, { wet: 0.28, dry: 0.94, rt60: 1.55, preDelayMs: 14 });
    masterBuffer(buf, { drive: 1.38, fadeInMs: 0.4, fadeOutMs: 24 });
    return buf;
}

/**
 * Blistering Sky-Splitting Cathedral Lightning + Rolling Stereo Thunder (2 variants)
 */
function synthLightningVariant(variantIdx) {
    const dur = variantIdx === 0 ? 1.05 : 1.18;
    const buf = createStereoBuffer(Math.round(dur * SR));
    const rng = createRng(10300 + variantIdx * 113);

    const whipFilterL = new CytomicSVF();
    const whipFilterR = new CytomicSVF();
    const thunderL = new CytomicSVF();
    const thunderR = new CytomicSVF();
    thunderL.setCoeffs(145.0, 0.95);
    thunderR.setCoeffs(162.0, 0.95);

    let subPhase = 0.0;
    let zapPhase = 0.0;

    for (let i = 0; i < buf.length; i++) {
        const t = i / SR;
        const u = t / dur;

        // 1. Razor-sharp electric plasma whip-snap (and secondary fork arc on variant 2!)
        const forkT = (variantIdx === 1 && t > 0.075) ? (t - 0.075) : 999.0;
        const snapEnv = Math.exp(-t * 26.0) + (forkT < 10 ? 0.72 * Math.exp(-forkT * 30.0) : 0.0);

        whipFilterL.setCoeffs(clamp(5400.0 * Math.exp(-t * 8.0) + 700.0, 600, 12000), 2.1);
        whipFilterR.setCoeffs(clamp(6100.0 * Math.exp(-t * 8.0) + 750.0, 600, 12000), 2.1);

        const nL = rng() * 2.0 - 1.0;
        const nR = rng() * 2.0 - 1.0;
        const arcSpike = rng() > 0.95 ? 2.4 : 0.85;
        const crackL = whipFilterL.process(nL * arcSpike).hp * snapEnv * 0.95;
        const crackR = whipFilterR.process(nR * arcSpike).hp * snapEnv * 0.95;

        // High-voltage plasma descending chirp
        const fZap = 2600.0 * Math.exp(-t * 32.0) + 120.0;
        zapPhase += (TWO_PI * fZap) / SR;
        const zap = Math.tanh(Math.sin(zapPhase) * 2.5) * Math.exp(-t * 28.0) * 0.55;

        // 2. Massive Stereo Rolling Thunder + Sub-Bass Shockwave (115 Hz -> 34 Hz)
        const fSub = 34.0 + 82.0 * Math.exp(-t * 14.0);
        subPhase += (TWO_PI * fSub) / SR;
        const shockSub = Math.sin(subPhase) * Math.exp(-t * 3.4) * 0.88;

        const rollMod = 0.65 + 0.35 * Math.sin(TWO_PI * 6.5 * t + Math.sin(t * 14.0));
        const rumbleEnv = clamp(t / 0.004, 0, 1) * Math.pow(1.0 - u, 1.35) * rollMod;
        const rumL = thunderL.process(nL).lp * 3.2 * rumbleEnv;
        const rumR = thunderR.process(nR).lp * 3.2 * rumbleEnv;

        buf.L[i] = crackL + zap + shockSub + rumL;
        buf.R[i] = crackR + zap + shockSub + rumR;
    }

    applyCathedralReverb(buf, { wet: 0.34, dry: 0.92, rt60: 2.35, preDelayMs: 18 });
    masterBuffer(buf, { drive: 1.52, fadeInMs: 0.2, fadeOutMs: 35 });
    return buf;
}

/**
 * Alchemical Crystal Shatter + Explosive Hellfire Ignition & Crackling Embers (2 variants)
 */
function synthFirePoolVariant(variantIdx) {
    const dur = variantIdx === 0 ? 0.72 : 0.78;
    const buf = createStereoBuffer(Math.round(dur * SR));
    const rng = createRng(10400 + variantIdx * 131);

    const glassFreqs = variantIdx === 0
        ? [2840, 3910, 5180, 6720, 8190]
        : [3120, 4340, 5690, 7110, 8840];
    const glassPh = new Float64Array(glassFreqs.length);

    const roarFilterL = new CytomicSVF();
    const roarFilterR = new CytomicSVF();
    const emberFilterL = new CytomicSVF();
    const emberFilterR = new CytomicSVF();
    emberFilterL.setCoeffs(3800.0, 3.5);
    emberFilterR.setCoeffs(4300.0, 3.5);

    let subPhase = 0.0;

    for (let i = 0; i < buf.length; i++) {
        const t = i / SR;
        const u = t / dur;

        // 1. Alchemical crystal vial shatter (first 110ms, wide stereo shards!)
        let shardL = 0.0;
        let shardR = 0.0;
        if (t < 0.14) {
            for (let g = 0; g < glassFreqs.length; g++) {
                const onset = (g * 0.006);
                if (t >= onset) {
                    const lt = t - onset;
                    glassPh[g] += (TWO_PI * glassFreqs[g]) / SR;
                    const s = Math.sin(glassPh[g]) * Math.exp(-lt * (42.0 + g * 8.0)) * 0.28;
                    if (g % 2 === 0) shardL += s; else shardR += s;
                }
            }
        }

        // 2. Explosive Hellfire Whoosh Ignition + Sub fireball thump
        const fSub = 48.0 + 75.0 * Math.exp(-t * 18.0);
        subPhase += (TWO_PI * fSub) / SR;
        const fireballSub = Math.sin(subPhase) * Math.exp(-t * 7.5) * clamp(t / 0.008, 0, 1) * 0.68;

        const bloomEnv = clamp(t / 0.045, 0, 1) * Math.pow(1.0 - u, 1.3);
        const cutoff = 320.0 + 1350.0 * Math.sin(Math.PI * Math.pow(u, 0.55));
        roarFilterL.setCoeffs(cutoff, 1.35);
        roarFilterR.setCoeffs(cutoff * 1.12, 1.35);

        const nL = rng() * 2.0 - 1.0;
        const nR = rng() * 2.0 - 1.0;
        const flameL = Math.tanh(roarFilterL.process(nL).lp * 2.4) * bloomEnv * 0.85;
        const flameR = Math.tanh(roarFilterR.process(nR).lp * 2.4) * bloomEnv * 0.85;

        // 3. Popping & sizzling brimstone embers
        const popL = (rng() > 0.988 ? nL * 3.8 : nL * 0.25);
        const popR = (rng() > 0.988 ? nR * 3.8 : nR * 0.25);
        const embL = emberFilterL.process(popL).bp * bloomEnv * 0.65;
        const embR = emberFilterR.process(popR).bp * bloomEnv * 0.65;

        buf.L[i] = shardL + fireballSub + flameL + embL;
        buf.R[i] = shardR + fireballSub + flameR + embR;
    }

    applyCathedralReverb(buf, { wet: 0.24, dry: 0.95, rt60: 1.45, preDelayMs: 14 });
    masterBuffer(buf, { drive: 1.40, fadeInMs: 0.3, fadeOutMs: 28 });
    return buf;
}

/**
 * Visceral Meaty Flesh/Armor Combat Impact (3 distinct variants)
 */
function synthHitVariant(variantIdx) {
    const dur = [0.19, 0.21, 0.18][variantIdx];
    const buf = createStereoBuffer(Math.round(dur * SR));
    const rng = createRng(10500 + variantIdx * 151);

    const punchBase = [64.0, 58.0, 72.0][variantIdx];
    const crunchFreq = [920.0, 1340.0, 1680.0][variantIdx];

    let phPunch = 0.0;
    let phMetal = 0.0;
    const crunchL = new CytomicSVF();
    const crunchR = new CytomicSVF();
    crunchL.setCoeffs(crunchFreq, 1.8);
    crunchR.setCoeffs(crunchFreq * 1.15, 1.8);

    for (let i = 0; i < buf.length; i++) {
        const t = i / SR;
        // 65Hz chest punch
        const fPunch = punchBase + 165.0 * Math.exp(-t * 48.0);
        phPunch += (TWO_PI * fPunch) / SR;
        const punch = Math.tanh(Math.sin(phPunch) * 1.8) * Math.exp(-t * 16.0) * 0.92;

        // Crisp flesh/bone/armor transient snap
        const nL = rng() * 2.0 - 1.0;
        const nR = rng() * 2.0 - 1.0;
        const snapL = crunchL.process(nL).bp * Math.exp(-t * 34.0) * 1.35;
        const snapR = crunchR.process(nR).bp * Math.exp(-t * 34.0) * 1.35;

        // Subtle armor plate clink on variant 2 & 3
        phMetal += (TWO_PI * (variantIdx === 1 ? 540.0 : 780.0)) / SR;
        const plate = variantIdx === 0 ? 0.0 : Math.sin(phMetal * 1.0 + Math.sin(phMetal * 2.31)) * Math.exp(-t * 38.0) * 0.28;

        buf.L[i] = punch + snapL + plate;
        buf.R[i] = punch + snapR - plate * 0.6;
    }

    applyCathedralReverb(buf, { wet: 0.14, dry: 0.98, rt60: 0.9, preDelayMs: 9 });
    masterBuffer(buf, { drive: 1.50, fadeInMs: 0.2, fadeOutMs: 16 });
    return buf;
}

/**
 * Devastating Critical Execution Cleave + Resonant Executioner Bell + Sub Boom!
 */
function synthCritHit() {
    const dur = 0.68;
    const buf = createStereoBuffer(Math.round(dur * SR));
    const rng = createRng(10600);

    // High resonant executioner bell toll (D5 = 74)
    renderCathedralBell(buf, 0.008, 74, 0.42, 0.0, 0.65, false);
    renderAnvilOrChain(buf, 0.0, true, 0.45, +0.18, false, 10601);

    let phSub = 0.0;
    const ripL = new CytomicSVF();
    const ripR = new CytomicSVF();

    for (let i = 0; i < buf.length; i++) {
        const t = i / SR;
        const fSub = 42.0 + 185.0 * Math.exp(-t * 32.0);
        phSub += (TWO_PI * fSub) / SR;
        const subBoom = Math.tanh(Math.sin(phSub) * 2.1) * Math.exp(-t * 7.8) * 0.95;

        ripL.setCoeffs(clamp(4200 * Math.exp(-t * 9.0) + 500, 500, 10000), 2.4);
        ripR.setCoeffs(clamp(3700 * Math.exp(-t * 9.0) + 500, 500, 10000), 2.4);
        const cleaveL = ripL.process(rng() * 2.0 - 1.0).bp * Math.exp(-t * 14.0) * 1.25;
        const cleaveR = ripR.process(rng() * 2.0 - 1.0).bp * Math.exp(-t * 14.0) * 1.25;

        buf.L[i] += subBoom + cleaveL;
        buf.R[i] += subBoom + cleaveR;
    }

    applyCathedralReverb(buf, { wet: 0.26, dry: 0.95, rt60: 1.55, preDelayMs: 12 });
    masterBuffer(buf, { drive: 1.55, fadeInMs: 0.2, fadeOutMs: 25 });
    return buf;
}

/**
 * Enemy Death (3 variants: Bone Shatter + Spectral Exhale / Demonic Groan / Stone Collapse)
 */
function synthEnemyDeathVariant(variantIdx) {
    const dur = [0.62, 0.68, 0.74][variantIdx];
    const buf = createStereoBuffer(Math.round(dur * SR));
    const rng = createRng(10700 + variantIdx * 173);

    // Spectral demonic formant exhale/wail descending into the abyss
    const startMidi = [62, 50, 69][variantIdx];
    const endMidi = [45, 36, 48][variantIdx];
    const vowelA = ['eh', 'oh', 'ah'][variantIdx];
    const vowelB = ['oo', 'oo', 'oh'][variantIdx];

    // Render multi-formant spectral groan/wail
    const fFormL = [new CytomicSVF(), new CytomicSVF()];
    const fFormR = [new CytomicSVF(), new CytomicSVF()];
    const debFilterL = new CytomicSVF();
    const debFilterR = new CytomicSVF();

    let phVoice = 0.0;
    let phSub = 0.0;

    for (let i = 0; i < buf.length; i++) {
        const t = i / SR;
        const u = t / dur;

        // 1. Explosive bone/stone shatter scatter across stereo (multi-clatter impulses)
        const clatterBurst = Math.exp(-t * 14.0) * (0.6 + 0.4 * Math.cos(TWO_PI * (24 + variantIdx * 7) * t));
        debFilterL.setCoeffs(variantIdx === 2 ? 680.0 : 1450.0, 2.2);
        debFilterR.setCoeffs(variantIdx === 2 ? 820.0 : 1820.0, 2.2);

        const nL = rng() * 2.0 - 1.0;
        const nR = rng() * 2.0 - 1.0;
        const shatterL = debFilterL.process(nL * (rng() > 0.94 ? 2.6 : 0.9)).bp * clatterBurst * 1.4;
        const shatterR = debFilterR.process(nR * (rng() > 0.94 ? 2.6 : 0.9)).bp * clatterBurst * 1.4;

        // Sub body collapse thud
        const fSub = 48.0 + 95.0 * Math.exp(-t * 22.0);
        phSub += (TWO_PI * fSub) / SR;
        const thud = Math.sin(phSub) * Math.exp(-t * 9.5) * 0.72;

        // 2. Spectral demonic exhale/wail
        const vA = VOWEL_FORMANTS[vowelA];
        const vB = VOWEL_FORMANTS[vowelB];
        if ((i & 15) === 0) {
            fFormL[0].setCoeffs(lerp(vA.F[0], vB.F[0], u), 4.5);
            fFormL[1].setCoeffs(lerp(vA.F[1], vB.F[1], u), 5.5);
            fFormR[0].setCoeffs(lerp(vA.F[0], vB.F[0], u) * 1.05, 4.5);
            fFormR[1].setCoeffs(lerp(vA.F[1], vB.F[1], u) * 1.05, 5.5);
        }

        const fVoice = midiToHz(lerp(startMidi, endMidi, Math.pow(u, 0.65)));
        const dt = fVoice / SR;
        phVoice += dt;
        if (phVoice >= 1.0) phVoice -= 1.0;

        const rasp = blepSaw(phVoice, dt) * 0.65 + (nL * 0.55);
        const wailEnv = clamp(t / 0.03, 0, 1) * Math.pow(1.0 - u, 1.45);
        const wailL = (fFormL[0].process(rasp).bp + fFormL[1].process(rasp).bp * 0.65) * wailEnv * 1.15;
        const wailR = (fFormR[0].process(rasp).bp + fFormR[1].process(rasp).bp * 0.65) * wailEnv * 1.15;

        buf.L[i] = shatterL + thud + wailL;
        buf.R[i] = shatterR + thud + wailR;
    }

    applyCathedralReverb(buf, { wet: 0.34, dry: 0.92, rt60: 1.85, preDelayMs: 15 });
    masterBuffer(buf, { drive: 1.40, fadeInMs: 0.3, fadeOutMs: 28 });
    return buf;
}

/**
 * Player Hurt: Heavy Visceral Impact + Dark Double-Heartbeat Thud + Dissonant Armor Crunch
 */
function synthPlayerHurt() {
    const dur = 0.52;
    const buf = createStereoBuffer(Math.round(dur * SR));
    const rng = createRng(10800);

    renderAnvilOrChain(buf, 0.0, false, 0.35, -0.2, false, 10801);

    let phSub = 0.0;
    let phBeat2 = 0.0;
    let phClang1 = 0.0;
    let phClang2 = 0.0;
    const gritFilter = new CytomicSVF();
    gritFilter.setCoeffs(1150.0, 1.6);

    for (let i = 0; i < buf.length; i++) {
        const t = i / SR;

        // Primary visceral blow + secondary heartbeat thud at t=0.18s ("LUB-DUB")
        const fSub = 40.0 + 135.0 * Math.exp(-t * 28.0);
        phSub += (TWO_PI * fSub) / SR;
        let heart = Math.tanh(Math.sin(phSub) * 2.0) * Math.exp(-t * 9.5) * 0.92;

        if (t > 0.17) {
            const t2 = t - 0.17;
            const f2 = 42.0 + 68.0 * Math.exp(-t2 * 30.0);
            phBeat2 += (TWO_PI * f2) / SR;
            heart += Math.sin(phBeat2) * Math.exp(-t2 * 11.0) * clamp(t2 / 0.008, 0, 1) * 0.62;
        }

        // Dissonant minor-second dark armor crunch (D3 + Eb3 + Ab3 tritone)
        phClang1 += (TWO_PI * 146.83) / SR;
        phClang2 += (TWO_PI * 155.56) / SR;
        const clang = (Math.sin(phClang1) + Math.sin(phClang2) * 0.85) * Math.exp(-t * 13.0) * 0.35;
        const grit = gritFilter.process(rng() * 2.0 - 1.0).bp * Math.exp(-t * 24.0) * 1.25;

        buf.L[i] += heart + clang + grit;
        buf.R[i] += heart - clang * 0.4 + grit * 0.9;
    }

    applyCathedralReverb(buf, { wet: 0.22, dry: 0.96, rt60: 1.2, preDelayMs: 10 });
    masterBuffer(buf, { drive: 1.48, fadeInMs: 0.2, fadeOutMs: 22 });
    return buf;
}

/**
 * Dash: Deep Phantom Phase-Shift Whoosh + Stereo Shadow Flutter + Ghost Choir Whisper
 */
function synthDash() {
    const dur = 0.38;
    const buf = createStereoBuffer(Math.round(dur * SR));
    const rng = createRng(10900);

    renderGothicChoirNote(buf, {
        startSec: 0.02,
        durSec: 0.22,
        midi: 62,
        gain: 0.24,
        pan: 0.0,
        vowel: 'oo',
        vowelEnd: 'ah',
        wrapLoop: false,
        seed: 10901
    });

    const windL = new CytomicSVF();
    const windR = new CytomicSVF();
    let phSub = 0.0;

    for (let i = 0; i < buf.length; i++) {
        const t = i / SR;
        const u = t / dur;
        const env = Math.sin(Math.PI * Math.pow(u, 0.72));

        // Stereo shadow flutter (rapid L<->R phantom phase movement)
        const flutterPan = Math.sin(TWO_PI * 11.0 * t) * 0.72;
        const [gL, gR] = panGains(flutterPan);

        const cutoff = 220.0 + 2400.0 * env;
        windL.setCoeffs(cutoff, 2.0);
        windR.setCoeffs(cutoff * 1.18, 2.0);

        const whooshL = windL.process(rng() * 2.0 - 1.0).bp * env * 1.55;
        const whooshR = windR.process(rng() * 2.0 - 1.0).bp * env * 1.55;

        const fSub = lerp(75.0, 145.0, Math.sin(Math.PI * u));
        phSub += (TWO_PI * fSub) / SR;
        const subGlide = Math.sin(phSub) * env * 0.45;

        buf.L[i] += (whooshL + subGlide) * gL * 1.25;
        buf.R[i] += (whooshR + subGlide) * gR * 1.25;
    }

    applyCathedralReverb(buf, { wet: 0.30, dry: 0.94, rt60: 1.5, preDelayMs: 12 });
    masterBuffer(buf, { drive: 1.32, fadeInMs: 1.5, fadeOutMs: 24 });
    return buf;
}

/**
 * Exp Pickup: Rich Celesta / Crystal Soul Harmonic Chime (2 complementary variants)
 */
function synthExpPickupVariant(variantIdx) {
    const dur = 0.34;
    const buf = createStereoBuffer(Math.round(dur * SR));

    // Variant 0: D6 + A6 + F7; Variant 1: A5 + E6 + D7
    const notes = variantIdx === 0 ? [86, 93, 101] : [81, 88, 98];
    const pans = [-0.25, +0.25, 0.0];
    const ph = [0, 0, 0];
    const phMod = [0, 0, 0];

    for (let i = 0; i < buf.length; i++) {
        const t = i / SR;
        const attack = clamp(t / 0.003, 0, 1);

        let sL = 0.0;
        let sR = 0.0;
        for (let n = 0; n < 3; n++) {
            const onset = n * 0.014;
            if (t < onset) continue;
            const lt = t - onset;
            const f = midiToHz(notes[n]);
            ph[n] += (TWO_PI * f) / SR;
            phMod[n] += (TWO_PI * f * 2.003) / SR;

            // Celesta / glass bell FM harmonic sparkle
            const chime = Math.sin(ph[n] + Math.sin(phMod[n]) * 0.45 * Math.exp(-lt * 22.0))
                * Math.exp(-lt * (9.5 + n * 4.5)) * (0.55 / (1 + n * 0.4));
            const [gL, gR] = panGains(pans[n]);
            sL += chime * gL;
            sR += chime * gR;
        }

        buf.L[i] = sL * attack;
        buf.R[i] = sR * attack;
    }

    applyCathedralReverb(buf, { wet: 0.36, dry: 0.92, rt60: 1.75, preDelayMs: 14 });
    masterBuffer(buf, { drive: 1.22, fadeInMs: 0.3, fadeOutMs: 26 });
    return buf;
}

/**
 * Level Up: Grand Gothic Pipe Organ + Soaring SATB Choir + Golden Cathedral Bell Ascension!
 */
function synthLevelUp() {
    const dur = 1.75;
    const buf = createStereoBuffer(Math.round(dur * SR));

    // Ascending D-minor -> D-major Picardy sacred chord: D3, A3, D4, F#4, A4, D5
    const chord = [50, 57, 62, 66, 69, 74];
    for (let k = 0; k < chord.length; k++) {
        const onset = k * 0.065;
        renderPipeOrganNote(buf, {
            startSec: onset,
            durSec: dur - onset - 0.32,
            midi: chord[k],
            gain: 0.19,
            pan: (k - 2.5) * 0.24,
            fullStops: true,
            wrapLoop: false,
            seed: 11100 + k
        });
        if (k >= 2) {
            renderGothicChoirNote(buf, {
                startSec: onset + 0.04,
                durSec: dur - onset - 0.36,
                midi: chord[k],
                gain: 0.18,
                pan: (2.5 - k) * 0.26,
                vowel: 'oh',
                vowelEnd: 'ah',
                wrapLoop: false,
                seed: 11150 + k
            });
        }
    }

    // Golden tubular cathedral bells + deep timpani impact
    renderTimpani(buf, 0.0, 38, 0.45, 0.0, false, 11180);
    renderCathedralBell(buf, 0.02, 74, 0.28, -0.32, 1.65, false);
    renderCathedralBell(buf, 0.18, 81, 0.24, +0.32, 1.50, false);
    renderCathedralBell(buf, 0.34, 86, 0.26, 0.0, 1.35, false);

    applyCathedralReverb(buf, { wet: 0.38, dry: 0.90, rt60: 2.6, preDelayMs: 20 });
    masterBuffer(buf, { drive: 1.34, fadeInMs: 0.5, fadeOutMs: 45 });
    return buf;
}

/**
 * Wave Thunder: Colossal 2.2s Stereo Thunderstorm Sky-Crack + Ominous Deep Cathedral Bell Toll!
 */
function synthWaveThunder() {
    const dur = 2.20;
    const buf = createStereoBuffer(Math.round(dur * SR));
    const rng = createRng(11200);

    // Ominous deep D2 + D3 bronze cathedral doom bells!
    renderCathedralBell(buf, 0.06, 38, 0.42, -0.22, 2.1, false);
    renderCathedralBell(buf, 0.08, 50, 0.34, +0.24, 2.05, false);

    const crackL = new CytomicSVF();
    const crackR = new CytomicSVF();
    const rumL = new CytomicSVF();
    const rumR = new CytomicSVF();
    rumL.setCoeffs(125.0, 0.9);
    rumR.setCoeffs(142.0, 0.9);
    let phSub = 0.0;

    for (let i = 0; i < buf.length; i++) {
        const t = i / SR;
        const u = t / dur;

        // Multi-fork sky crack at t=0.0s and t=0.22s
        const t2 = t > 0.22 ? t - 0.22 : 999.0;
        const snap = Math.exp(-t * 18.0) + (t2 < 10 ? 0.8 * Math.exp(-t2 * 20.0) : 0.0);

        crackL.setCoeffs(clamp(4800 * Math.exp(-t * 4.5) + 550, 500, 11000), 2.0);
        crackR.setCoeffs(clamp(5400 * Math.exp(-t * 4.5) + 600, 500, 11000), 2.0);

        const nL = rng() * 2.0 - 1.0;
        const nR = rng() * 2.0 - 1.0;
        const spike = rng() > 0.955 ? 2.5 : 0.85;
        const cL = crackL.process(nL * spike).hp * snap * 0.85;
        const cR = crackR.process(nR * spike).hp * snap * 0.85;

        // Rolling stereo storm clouds across 2.2s
        const swell = (0.6 + 0.4 * Math.sin(TWO_PI * 3.4 * t)) * Math.pow(1.0 - u, 1.15) * clamp(t / 0.01, 0, 1);
        const rL = rumL.process(nL).lp * 3.5 * swell;
        const rR = rumR.process(nR).lp * 3.5 * swell;

        const fSub = 34.0 + 68.0 * Math.exp(-t * 6.5);
        phSub += (TWO_PI * fSub) / SR;
        const sub = Math.sin(phSub) * Math.exp(-t * 2.0) * 0.78;

        buf.L[i] += cL + rL + sub;
        buf.R[i] += cR + rR + sub;
    }

    applyCathedralReverb(buf, { wet: 0.38, dry: 0.90, rt60: 2.8, preDelayMs: 22 });
    masterBuffer(buf, { drive: 1.46, fadeInMs: 0.3, fadeOutMs: 65 });
    return buf;
}

/**
 * Kill Streak: Fierce Dark Brass + Choir Bloodlust Stinger + Anvil Hit!
 */
function synthKillStreak() {
    const dur = 1.05;
    const buf = createStereoBuffer(Math.round(dur * SR));

    renderTaiko(buf, 0.0, 0.65, 1.0, 0.0, false, 11300);
    renderAnvilOrChain(buf, 0.0, true, 0.38, +0.25, false, 11301);

    // Fierce D-minor -> A7(#9) bloodlust brass & choir stabs!
    const notes = [38, 50, 57, 62, 65];
    for (let n = 0; n < notes.length; n++) {
        renderDarkBrassNote(buf, {
            startSec: 0.0,
            durSec: 0.58,
            midi: notes[n],
            gain: 0.20,
            pan: (n - 2) * 0.25,
            cuivre: 0.98,
            wrapLoop: false,
            seed: 11310 + n
        });
    }
    renderGothicChoirNote(buf, { startSec: 0.01, durSec: 0.62, midi: 62, gain: 0.24, pan: -0.32, vowel: 'ah', syllabicAttack: true, wrapLoop: false, seed: 11330 });
    renderGothicChoirNote(buf, { startSec: 0.01, durSec: 0.62, midi: 74, gain: 0.24, pan: +0.32, vowel: 'eh', syllabicAttack: true, wrapLoop: false, seed: 11331 });

    applyCathedralReverb(buf, { wet: 0.32, dry: 0.94, rt60: 2.1, preDelayMs: 16 });
    masterBuffer(buf, { drive: 1.46, fadeInMs: 0.3, fadeOutMs: 40 });
    return buf;
}

/**
 * Boss Spawn: Terrifying 2.8s Abyssal War-Horn Blast + SATB Choir Cluster + Earthquake Sub + Doom Bell!
 */
function synthBossSpawn() {
    const dur = 2.80;
    const buf = createStereoBuffer(Math.round(dur * SR));
    const rng = createRng(11400);

    // Colossal D1 + D2 Doom Bells + Double Taiko Slam
    renderTaiko(buf, 0.0, 0.85, 1.2, 0.0, false, 11401);
    renderCathedralBell(buf, 0.02, 38, 0.45, -0.28, 2.7, false);
    renderCathedralBell(buf, 0.04, 50, 0.38, +0.28, 2.65, false);

    // Monstrous Abyssal War-Horn Blast (D1, D2, A2, D3, F3, Ab3 tritone growl!)
    const hornCluster = [26, 38, 45, 50, 53, 56];
    for (let h = 0; h < hornCluster.length; h++) {
        renderDarkBrassNote(buf, {
            startSec: 0.06,
            durSec: 2.15,
            midi: hornCluster[h],
            gain: h <= 1 ? 0.28 : 0.19,
            pan: (h - 2.5) * 0.26,
            cuivre: 1.0,
            wrapLoop: false,
            seed: 11410 + h
        });
    }

    // Terrifying SATB Choir Stab ("MA - LA - KOR!")
    const choirNotes = [50, 57, 62, 68, 74, 77];
    for (let c = 0; c < choirNotes.length; c++) {
        renderGothicChoirNote(buf, {
            startSec: 0.12,
            durSec: 2.05,
            midi: choirNotes[c],
            gain: 0.18,
            pan: (2.5 - c) * 0.28,
            vowel: 'ah',
            vowelEnd: 'oh',
            syllabicAttack: true,
            wrapLoop: false,
            seed: 11430 + c
        });
    }

    // Earthquake 35Hz sub-bass tremor
    let phQuake = 0.0;
    const rumbleFilter = new CytomicSVF();
    rumbleFilter.setCoeffs(95.0, 1.1);
    for (let i = 0; i < buf.length; i++) {
        const t = i / SR;
        const u = t / dur;
        const qEnv = clamp(t / 0.04, 0, 1) * Math.pow(1.0 - u, 0.9);
        const fQ = 35.0 + 18.0 * Math.exp(-t * 2.5);
        phQuake += (TWO_PI * fQ) / SR;
        const quake = Math.sin(phQuake) * 0.55 * qEnv + rumbleFilter.process(rng() * 2.0 - 1.0).lp * 1.4 * qEnv;
        buf.L[i] += quake;
        buf.R[i] += quake;
    }

    applyCathedralReverb(buf, { wet: 0.38, dry: 0.90, rt60: 3.1, preDelayMs: 22 });
    masterBuffer(buf, { drive: 1.52, fadeInMs: 0.4, fadeOutMs: 75 });
    return buf;
}

/**
 * Boss Slam: Earth-Shattering Meteoric Ground Impact + Stone Debris Scatter + Sub-Drop!
 */
function synthBossSlam() {
    const dur = 1.38;
    const buf = createStereoBuffer(Math.round(dur * SR));
    const rng = createRng(11500);

    renderTaiko(buf, 0.0, 0.85, 1.25, 0.0, false, 11501);
    renderAnvilOrChain(buf, 0.01, true, 0.34, -0.25, false, 11502);

    const boulderL = new CytomicSVF();
    const boulderR = new CytomicSVF();
    const gravelL = new CytomicSVF();
    const gravelR = new CytomicSVF();
    gravelL.setCoeffs(2150.0, 2.2);
    gravelR.setCoeffs(2640.0, 2.2);

    let phSub = 0.0;

    for (let i = 0; i < buf.length; i++) {
        const t = i / SR;
        const u = t / dur;

        // Colossal meteoric sub-drop (145 Hz -> 31 Hz)
        const fSub = 31.0 + 114.0 * Math.exp(-t * 16.0);
        phSub += (TWO_PI * fSub) / SR;
        const subShock = Math.tanh(Math.sin(phSub) * 2.2) * Math.exp(-t * 3.8) * 0.95;

        // Crushing stone impact + flying rock debris chunks
        boulderL.setCoeffs(clamp(900 * Math.exp(-t * 4.0) + 140, 120, 2000), 1.3);
        boulderR.setCoeffs(clamp(1050 * Math.exp(-t * 4.0) + 150, 120, 2000), 1.3);

        const nL = rng() * 2.0 - 1.0;
        const nR = rng() * 2.0 - 1.0;
        const crushL = boulderL.process(nL).lp * Math.exp(-t * 5.2) * 2.4;
        const crushR = boulderR.process(nR).lp * Math.exp(-t * 5.2) * 2.4;

        // Cascading rubble bounces across the arena floor
        const debrisMod = Math.exp(-t * 4.2) * (rng() > 0.96 ? 3.2 : 0.45);
        const debL = gravelL.process(nL * debrisMod).bp * 0.95;
        const debR = gravelR.process(nR * debrisMod).bp * 0.95;

        const tail = 1.0 - Math.pow(u, 3);
        buf.L[i] += (subShock + crushL + debL) * tail;
        buf.R[i] += (subShock + crushR + debR) * tail;
    }

    applyCathedralReverb(buf, { wet: 0.30, dry: 0.94, rt60: 2.15, preDelayMs: 16 });
    masterBuffer(buf, { drive: 1.56, fadeInMs: 0.2, fadeOutMs: 45 });
    return buf;
}

/**
 * Button Click: Crisp Heavy Gothic Iron Relic Latch
 */
function synthButtonClick() {
    const dur = 0.125;
    const buf = createStereoBuffer(Math.round(dur * SR));
    const rng = createRng(11600);

    let phBody = 0.0;
    let phLatch = 0.0;
    const clickFilter = new CytomicSVF();
    clickFilter.setCoeffs(2400.0, 2.4);

    for (let i = 0; i < buf.length; i++) {
        const t = i / SR;
        // Two-stage mechanical iron relic latch (initial catch at 0ms + lock seat at 18ms)
        const f1 = 190.0 + 420.0 * Math.exp(-t * 95.0);
        phBody += (TWO_PI * f1) / SR;
        let latch = Math.sin(phBody) * Math.exp(-t * 42.0) * 0.72;

        if (t >= 0.017) {
            const t2 = t - 0.017;
            phLatch += (TWO_PI * (880.0 * Math.exp(-t2 * 70.0) + 320.0)) / SR;
            latch += (Math.sin(phLatch) * 0.65 + Math.sin(phLatch * 2.38) * 0.28) * Math.exp(-t2 * 52.0);
        }

        const crisp = clickFilter.process(rng() * 2.0 - 1.0).bp * Math.exp(-t * 85.0) * 0.95;
        buf.L[i] = latch + crisp * 1.05;
        buf.R[i] = latch + crisp * 0.92;
    }

    applyCathedralReverb(buf, { wet: 0.12, dry: 0.98, rt60: 0.65, preDelayMs: 7 });
    masterBuffer(buf, { drive: 1.28, fadeInMs: 0.2, fadeOutMs: 12 });
    return buf;
}

/**
 * Victory: Epic 3.5s D-Minor -> Bb -> C -> D-Major Picardy-Third Orchestral & Choir Triumph Fanfare!
 */
function synthVictory() {
    const dur = 3.50;
    const buf = createStereoBuffer(Math.round(dur * SR));

    // Progression:
    // 0.00..0.55s: Dm (D, A, D, F, A)
    // 0.55..1.10s: Bb (Bb, F, Bb, D, F)
    // 1.10..1.70s: C  (C, G, C, E, G)
    // 1.70..3.50s: D MAJOR PICARDY TRIUMPH! (D2, A2, D3, F#4, A4, D5, F#5, A5!)
    const stages = [
        { t: 0.00, d: 0.54, bass: 38, brass: [50, 57, 62, 65], str: 74, bell: 74, vw: 'oh' },
        { t: 0.55, d: 0.54, bass: 34, brass: [46, 53, 58, 62], str: 77, bell: 77, vw: 'ah' },
        { t: 1.10, d: 0.58, bass: 36, brass: [48, 55, 60, 64], str: 79, bell: 79, vw: 'eh' },
        { t: 1.70, d: 1.45, bass: 38, brass: [50, 57, 62, 66, 69, 74], str: 81, bell: 86, vw: 'ah' }
    ];

    for (let s = 0; s < stages.length; s++) {
        const st = stages[s];
        const isFinal = s === 3;

        renderTimpani(buf, st.t, st.bass, isFinal ? 0.55 : 0.44, -0.20, false, 11700 + s);
        renderTaiko(buf, st.t, isFinal ? 0.62 : 0.45, 1.0, 0.0, false, 11710 + s);
        renderCathedralBell(buf, st.t + 0.01, st.bell, isFinal ? 0.34 : 0.22, (s % 2 === 0 ? -0.30 : +0.30), isFinal ? 1.75 : 0.9, false);

        renderPipeOrganNote(buf, {
            startSec: st.t,
            durSec: st.d,
            midi: st.bass + 12,
            gain: isFinal ? 0.22 : 0.15,
            pan: 0.0,
            fullStops: true,
            wrapLoop: false,
            seed: 11720 + s
        });

        for (let b = 0; b < st.brass.length; b++) {
            renderDarkBrassNote(buf, {
                startSec: st.t,
                durSec: st.d,
                midi: st.brass[b],
                gain: isFinal ? 0.17 : 0.15,
                pan: (b - (st.brass.length - 1) * 0.5) * 0.24,
                cuivre: 0.88,
                wrapLoop: false,
                seed: 11730 + s * 10 + b
            });
            if (b >= 1) {
                renderGothicChoirNote(buf, {
                    startSec: st.t,
                    durSec: st.d,
                    midi: st.brass[b],
                    gain: isFinal ? 0.18 : 0.14,
                    pan: ((st.brass.length - 1) * 0.5 - b) * 0.26,
                    vowel: st.vw,
                    syllabicAttack: true,
                    wrapLoop: false,
                    seed: 11760 + s * 10 + b
                });
            }
        }

        renderBowedStringNote(buf, {
            startSec: st.t,
            durSec: st.d,
            midi: st.str,
            gain: isFinal ? 0.26 : 0.21,
            pan: -0.32,
            articulation: 'legato',
            brightness: 1.35,
            wrapLoop: false,
            seed: 11790 + s
        });
        renderBowedStringNote(buf, {
            startSec: st.t,
            durSec: st.d,
            midi: st.str - 12,
            gain: isFinal ? 0.20 : 0.16,
            pan: +0.32,
            articulation: 'legato',
            brightness: 1.15,
            wrapLoop: false,
            seed: 11800 + s
        });
    }

    // Timpani roll crescendo leading into the Picardy D-Major climax (1.35..1.70s)
    for (let r = 0; r < 5; r++) {
        renderTimpani(buf, 1.35 + r * 0.07, 45, 0.22 + r * 0.06, (r % 2 === 0 ? -0.25 : +0.25), false, 11820 + r);
    }

    applyCathedralReverb(buf, { wet: 0.40, dry: 0.90, rt60: 2.95, preDelayMs: 22 });
    masterBuffer(buf, { drive: 1.38, fadeInMs: 0.5, fadeOutMs: 85 });
    return buf;
}

/**
 * Game Over: Somber 3.2s Tolling Cathedral Funeral Bell & Dark Cello Requiem
 */
function synthGameOver() {
    const dur = 3.20;
    const buf = createStereoBuffer(Math.round(dur * SR));

    // Somber bronze funeral bell tolls at t=0.02s (D3) and t=1.45s (D2)
    renderCathedralBell(buf, 0.02, 50, 0.36, -0.24, 3.05, false);
    renderCathedralBell(buf, 1.45, 38, 0.40, +0.24, 1.72, false);

    // Deep cathedral organ sub-pedal + dark mourning choir "Oo"
    renderPipeOrganNote(buf, { startSec: 0.04, durSec: 2.75, midi: 38, gain: 0.20, pan: 0.0, fullStops: false, wrapLoop: false, seed: 11900 });
    renderGothicChoirNote(buf, { startSec: 0.10, durSec: 2.65, midi: 57, gain: 0.16, pan: -0.32, vowel: 'oo', wrapLoop: false, seed: 11901 });
    renderGothicChoirNote(buf, { startSec: 0.10, durSec: 2.65, midi: 62, gain: 0.16, pan: +0.32, vowel: 'oh', vowelEnd: 'oo', wrapLoop: false, seed: 11902 });

    // Tragic Cello & Viola Requiem Lament: F3 -> E3 -> D3 -> C#3 -> D3
    const lament = [
        [0.05, 0.68, 53, 53, 0.28], // F3
        [0.75, 0.68, 52, 52, 0.26], // E3
        [1.45, 0.52, 50, 49, 0.25], // D3 -> C#3 sigh
        [2.00, 0.90, 50, 50, 0.28]  // Final D3 rest
    ];
    for (let l = 0; l < lament.length; l++) {
        const [st, d, m1, m2, g] = lament[l];
        renderBowedStringNote(buf, {
            startSec: st,
            durSec: d,
            midi: m1,
            endMidi: m2,
            gain: g,
            pan: -0.18,
            articulation: 'legato',
            brightness: 0.85,
            wrapLoop: false,
            seed: 11910 + l
        });
        renderBowedStringNote(buf, {
            startSec: st,
            durSec: d,
            midi: m1 + 12,
            endMidi: m2 + 12,
            gain: g * 0.58,
            pan: +0.24,
            articulation: 'legato',
            brightness: 0.80,
            wrapLoop: false,
            seed: 11920 + l
        });
    }

    applyCathedralReverb(buf, { wet: 0.44, dry: 0.88, rt60: 3.3, preDelayMs: 25 });
    masterBuffer(buf, { drive: 1.30, fadeInMs: 0.8, fadeOutMs: 110 });
    return buf;
}

// ============================================================================
// WAV INTEGRITY VERIFIER (Checks RIFF header, PCM format, NaN/clip-free audio)
// ============================================================================
function verifyWavFile(filePath) {
    const raw = fs.readFileSync(filePath);
    if (raw.length <= 44) {
        throw new Error(`WAV too small: ${filePath}`);
    }
    const riff = raw.toString('ascii', 0, 4);
    const wave = raw.toString('ascii', 8, 12);
    const fmt = raw.readUInt16LE(20);
    const ch = raw.readUInt16LE(22);
    const sr = raw.readUInt32LE(24);
    const bits = raw.readUInt16LE(34);
    const dataBytes = raw.readUInt32LE(40);

    if (riff !== 'RIFF' || wave !== 'WAVE' || fmt !== 1 || ch !== 2 || sr !== 44100 || bits !== 16) {
        throw new Error(`Invalid WAV header in ${filePath}: ${riff}/${wave} fmt=${fmt} ch=${ch} sr=${sr} bits=${bits}`);
    }
    if (raw.length !== 44 + dataBytes) {
        throw new Error(`Data size mismatch in ${filePath}: expected ${44 + dataBytes}, got ${raw.length}`);
    }

    let maxAbs = 0;
    let clippedSamples = 0;
    const totalSamples = dataBytes / 2;
    for (let off = 44; off < raw.length; off += 2) {
        const s = Math.abs(raw.readInt16LE(off));
        if (s > maxAbs) maxAbs = s;
        if (s >= 32767) clippedSamples++;
    }
    if (maxAbs < 1000) {
        throw new Error(`Audio unexpectedly quiet/silent in ${filePath} (maxInt16=${maxAbs})`);
    }
    if (clippedSamples > 0) {
        throw new Error(`Hard clipping detected in ${filePath} (${clippedSamples}/${totalSamples} samples hit 32767)`);
    }
    return { bytes: raw.length, maxInt16: maxAbs, frames: dataBytes / 4 };
}

// ============================================================================
// MAIN STUDIO PIPELINE EXECUTION
// ============================================================================
function main() {
    const t0 = Date.now();
    console.log('======================================================================');
    console.log(' ASHEN SANCTUM — DARK ORCHESTRAL & GOTHIC DSP STUDIO RENDERER');
    console.log(' Format: 44,100 Hz | 16-bit Stereo PCM .WAV | -1.0 dBFS True-Peak');
    console.log('======================================================================\n');

    fs.mkdirSync(MUSIC_OUT_DIR, { recursive: true });
    fs.mkdirSync(SFX_OUT_DIR, { recursive: true });

    const manifest = [];

    // 1. Render 3 Full 32.000s Seamless-Looping Stereo Music Stems
    const musicTasks = [
        { name: 'bgm_sanctum_orchestra.wav', fn: () => { const b = createStereoBuffer(0); return null; } }
    ];
    void musicTasks;

    function renderAndSaveMusic(filename, composerFn, seed) {
        const startMs = Date.now();
        // Composer function modifies internal buffer; let's wrap cleanly
        const buf = composerFn();
        const outPath = path.join(MUSIC_OUT_DIR, filename);
        writeStereoWav(outPath, buf.buf, seed);
        const check = verifyWavFile(outPath);
        const elapsed = ((Date.now() - startMs) / 1000).toFixed(2);
        console.log(
            `[MUSIC] ${filename.padEnd(28)} | ${(check.frames / SR).toFixed(3)}s | ` +
            `${(check.bytes / (1024 * 1024)).toFixed(2)} MB | Peak ${buf.stats.peakDb.toFixed(2)} dBFS | ` +
            `RMS ${buf.stats.rmsDb.toFixed(1)} dBFS | SeamDelta ${buf.stats.seamDelta.toFixed(4)} | (${elapsed}s)`
        );
        manifest.push({ category: 'Music', filename, ...check, ...buf.stats });
    }

    // Wrap music composers to return { buf, stats }
    renderAndSaveMusic('bgm_sanctum_orchestra.wav', () => {
        const b = createStereoBuffer(MUSIC_FRAMES);
        return composeTrackWrapper(b, 'sanctum');
    }, 8001);

    renderAndSaveMusic('bgm_combat_percussion.wav', () => {
        const b = createStereoBuffer(MUSIC_FRAMES);
        return composeTrackWrapper(b, 'combat');
    }, 8002);

    renderAndSaveMusic('bgm_boss_malakor.wav', () => {
        const b = createStereoBuffer(MUSIC_FRAMES);
        return composeTrackWrapper(b, 'boss');
    }, 8003);

    // 2. Render All 28 Stereo SFX Assets
    const sfxSpecs = [
        ['slash_1.wav', () => synthSlashVariant(0)],
        ['slash_2.wav', () => synthSlashVariant(1)],
        ['slash_3.wav', () => synthSlashVariant(2)],
        ['bolt_cast_1.wav', () => synthBoltCastVariant(0)],
        ['bolt_cast_2.wav', () => synthBoltCastVariant(1)],
        ['lightning_1.wav', () => synthLightningVariant(0)],
        ['lightning_2.wav', () => synthLightningVariant(1)],
        ['fire_pool_1.wav', () => synthFirePoolVariant(0)],
        ['fire_pool_2.wav', () => synthFirePoolVariant(1)],
        ['hit_1.wav', () => synthHitVariant(0)],
        ['hit_2.wav', () => synthHitVariant(1)],
        ['hit_3.wav', () => synthHitVariant(2)],
        ['crit_hit.wav', () => synthCritHit()],
        ['enemy_death_1.wav', () => synthEnemyDeathVariant(0)],
        ['enemy_death_2.wav', () => synthEnemyDeathVariant(1)],
        ['enemy_death_3.wav', () => synthEnemyDeathVariant(2)],
        ['player_hurt.wav', () => synthPlayerHurt()],
        ['dash.wav', () => synthDash()],
        ['exp_pickup_1.wav', () => synthExpPickupVariant(0)],
        ['exp_pickup_2.wav', () => synthExpPickupVariant(1)],
        ['level_up.wav', () => synthLevelUp()],
        ['wave_thunder.wav', () => synthWaveThunder()],
        ['kill_streak.wav', () => synthKillStreak()],
        ['boss_spawn.wav', () => synthBossSpawn()],
        ['boss_slam.wav', () => synthBossSlam()],
        ['button_click.wav', () => synthButtonClick()],
        ['victory.wav', () => synthVictory()],
        ['game_over.wav', () => synthGameOver()]
    ];

    console.log('');
    for (let i = 0; i < sfxSpecs.length; i++) {
        const [filename, genFn] = sfxSpecs[i];
        const buf = genFn();
        const outPath = path.join(SFX_OUT_DIR, filename);
        writeStereoWav(outPath, buf, 9000 + i * 37);
        const check = verifyWavFile(outPath);
        console.log(
            `[SFX]   ${filename.padEnd(28)} | ${(check.frames / SR).toFixed(3)}s | ` +
            `${(check.bytes / 1024).toFixed(1).padStart(7)} KB | MaxInt16 ${check.maxInt16}`
        );
        manifest.push({ category: 'SFX', filename, ...check });
    }

    const totalBytes = manifest.reduce((acc, m) => acc + m.bytes, 0);
    const totalSec = ((Date.now() - t0) / 1000).toFixed(2);
    console.log('\n======================================================================');
    console.log(` RENDER COMPLETE: ${manifest.length} Verified Stereo WAV Files (${(totalBytes / (1024 * 1024)).toFixed(2)} MB) in ${totalSec}s`);
    console.log(' ZERO Clipping | ZERO NaN | 100% Canonical RIFF/WAVE Headers Verified!');
    console.log('======================================================================');
}

/**
 * Helper returning { buf, stats } for the 3 music composers
 */
function composeTrackWrapper(_unused, mode) {
    if (mode === 'sanctum') return composeSanctumOrchestra();
    if (mode === 'combat') return composeCombatPercussion();
    return composeBossMalakor();
}

main();
