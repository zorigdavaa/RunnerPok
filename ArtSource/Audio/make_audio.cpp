// Makes every sound and music track of the game from code, so all of it is original.
// Build and run from the project folder:
//   clang++ -O2 -std=c++17 ArtSource/Audio/make_audio.cpp -o /tmp/make_audio && /tmp/make_audio Assets/Audio
#include <cmath>
#include <cstdint>
#include <cstdio>
#include <cstdlib>
#include <functional>
#include <string>
#include <vector>
using namespace std;
typedef vector<float> Buf;
const double SR = 44100, PI = 3.14159265358979;
static uint32_t seed = 1;
double rnd() { seed = seed * 1664525u + 1013904223u; return (seed >> 8) / 8388608.0 - 1.0; }
double hz(double midi) { return 440 * pow(2, (midi - 69) / 12); }
double clamp01(double x) { return x < 0 ? 0 : x > 1 ? 1 : x; }

struct Filter { // state variable filter
    double low = 0, band = 0;
    double lp(double in, double f, double q = 0.7) { step(in, f, q); return low; }
    double bp(double in, double f, double q = 0.7) { step(in, f, q); return band; }
    double hp(double in, double f, double q = 0.7) { step(in, f, q); return in - low - band / q; }
    void step(double in, double f, double q) {
        double g = tan(PI * min(f, SR * 0.45) / SR), k = 1 / q, a = 1 / (1 + g * (g + k));
        double v3 = in - ic2, v1 = a * ic1 + g * a * v3, v2 = ic2 + g * v1;
        ic1 = 2 * v1 - ic1; ic2 = 2 * v2 - ic2; band = v1; low = v2;
    }
    double ic1 = 0, ic2 = 0;
};

void writeWav(const string& path, const Buf& l, const Buf* r = nullptr) {
    FILE* f = fopen(path.c_str(), "wb");
    if (!f) { perror(path.c_str()); exit(1); }
    uint16_t ch = r ? 2 : 1; uint32_t n = l.size() * ch * 2, rate = SR, bytes = rate * ch * 2, x = 36 + n, sixteen = 16; uint16_t pcm = 1, align = ch * 2, bits = 16;
    fwrite("RIFF", 1, 4, f); fwrite(&x, 4, 1, f); fwrite("WAVEfmt ", 1, 8, f); fwrite(&sixteen, 4, 1, f); fwrite(&pcm, 2, 1, f); fwrite(&ch, 2, 1, f);
    fwrite(&rate, 4, 1, f); fwrite(&bytes, 4, 1, f); fwrite(&align, 2, 1, f); fwrite(&bits, 2, 1, f); fwrite("data", 1, 4, f); fwrite(&n, 4, 1, f);
    for (size_t i = 0; i < l.size(); i++) for (int c = 0; c < ch; c++) { int16_t s = (int16_t)lrint(max(-1.f, min(1.f, c ? (*r)[i] : l[i])) * 32767); fwrite(&s, 2, 1, f); }
    fclose(f);
}

// ---------------------------------------------------------------- effects
void sfx(const string& dir, const string& name, double seconds, double peak, function<double(double)> voice) {
    Buf b((size_t)(seconds * SR));
    double top = 1e-6;
    for (size_t i = 0; i < b.size(); i++) {
        double t = i / SR, edge = min(1.0, t / 0.002) * min(1.0, (seconds - t) / 0.02);
        b[i] = voice(t) * edge; top = max(top, (double)fabs(b[i]));
    }
    for (auto& s : b) s = tanh(s / top * 1.2) / tanh(1.2) * peak;
    writeWav(dir + "/Sfx/" + name + ".wav", b);
}
struct Osc { double p = 0; double sine(double f) { p += f / SR; return sin(2 * PI * p); }
    double tri(double f) { p += f / SR; double x = p - floor(p); return 4 * fabs(x - 0.5) - 1; }
    double square(double f) { p += f / SR; return tanh(4 * sin(2 * PI * p)); } };
double bell(double t, double f) { return t < 0 ? 0 : (sin(2 * PI * f * t + 1.6 * exp(-t * 14) * sin(2 * PI * f * 3 * t)) + 0.25 * sin(2 * PI * f * 2.01 * t) * exp(-t * 6)); }

void makeSfx(const string& d) {
    sfx(d, "coin", 0.32, 0.55, [](double t) { return bell(t, hz(83)) * exp(-t * 26) * 0.7 + (t > 0.055 ? bell(t - 0.055, hz(88)) * exp(-(t - 0.055) * 13) : 0); });
    { Filter f; sfx(d, "swing", 0.16, 0.5, [=](double t) mutable { double x = t / 0.16; return f.bp(rnd(), 900 + 3200 * sin(PI * x), 1.6) * pow(sin(PI * x), 1.5); }); }
    { Osc o; Filter f; sfx(d, "jump", 0.24, 0.55, [=](double t) mutable { double x = t / 0.24; return o.tri(300 + 520 * sqrt(x)) * exp(-t * 11) + 0.45 * f.bp(rnd(), 1200 + 2600 * x, 1.2) * exp(-t * 13); }); }
    { Filter f; sfx(d, "slide", 0.5, 0.5, [=](double t) mutable { return f.bp(rnd(), 1500 - 900 * t / 0.5, 0.9) * min(1.0, t / 0.03) * pow(1 - t / 0.5, 1.3) * (0.8 + 0.2 * sin(2 * PI * 31 * t)); }); }
    { Osc o; Filter f; sfx(d, "land", 0.18, 0.6, [=](double t) mutable { return o.sine(70 + 110 * exp(-t * 40)) * exp(-t * 24) + 0.4 * f.lp(rnd(), 1300) * exp(-t * 38); }); }
    { Osc o, w; Filter f; sfx(d, "launch", 0.55, 0.65, [=](double t) mutable { double x = t / 0.55; return o.tri(170 + 700 * pow(x, 0.7) + 45 * sin(2 * PI * 22 * t) * exp(-t * 7)) * exp(-t * 5) + w.sine(90 * exp(-t * 5) + 45) * exp(-t * 14) + 0.5 * f.bp(rnd(), 700 + 3500 * x, 1.2) * exp(-t * 6); }); }
    { Osc o, q; Filter f; sfx(d, "hurt", 0.4, 0.85, [=](double t) mutable { return o.sine(55 + 170 * exp(-t * 28)) * exp(-t * 10) * 1.2 + 0.35 * q.square(260 - 260 * t) * exp(-t * 15) + 0.7 * f.lp(rnd(), 2600 * exp(-t * 8) + 200) * exp(-t * 18); }); }
    { Osc o; Filter f; sfx(d, "hit", 0.13, 0.7, [=](double t) mutable { return o.tri(190 + 420 * exp(-t * 70)) * exp(-t * 32) + 0.7 * f.bp(rnd(), 2300, 0.8) * exp(-t * 70); }); }
    { Osc o; Filter f; sfx(d, "crit", 0.34, 0.75, [=](double t) mutable { return o.tri(130 + 500 * exp(-t * 45)) * exp(-t * 18) + 0.55 * bell(t, hz(90)) * exp(-t * 14) + 0.7 * f.bp(rnd(), 3200, 0.8) * exp(-t * 45); }); }
    { Osc o; Filter f; sfx(d, "enemy_down", 0.42, 0.75, [=](double t) mutable { return o.tri(620 * exp(-t * 6) + 70) * exp(-t * 8) + 0.8 * f.lp(rnd(), 4200 * exp(-t * 9) + 250) * exp(-t * 11); }); }
    { Osc o; Filter f, g; sfx(d, "boss_down", 1.9, 0.95, [=](double t) mutable { double b = o.sine(34 + 120 * exp(-t * 9)) * exp(-t * 2.3) * 1.3 + f.lp(rnd(), 5200 * exp(-t * 4) + 120) * exp(-t * 3);
        for (int i = 0; i < 3; i++) { double s = t - 0.16 - i * 0.13; if (s > 0) b += 0.5 * g.lp(rnd(), 2400) * exp(-s * 22); } return b; }); }
    { Filter f, g; Osc o; sfx(d, "splash", 0.8, 0.7, [=](double t) mutable { return f.bp(rnd(), 900 + 2400 * exp(-t * 6), 0.7) * min(1.0, t / 0.02) * exp(-t * 6) + 0.6 * g.lp(rnd(), 500) * exp(-t * 8) + 0.35 * o.sine(260 + 300 * t + 60 * sin(2 * PI * 13 * t)) * exp(-t * 7); }); }
    sfx(d, "button", 0.09, 0.5, [](double t) { return bell(t, hz(79)) * exp(-t * 60) + 0.4 * rnd() * exp(-t * 400); });
    sfx(d, "reward", 1.0, 0.6, [](double t) { double s = 0; int n[] = {74, 78, 81, 86, 90}; for (int i = 0; i < 5; i++) { double x = t - i * 0.07; if (x > 0) s += bell(x, hz(n[i])) * exp(-x * 5.5); } return s; });
    { Filter f; sfx(d, "go", 0.75, 0.7, [=](double t) mutable { double s = f.bp(rnd(), 500 + 5000 * pow(t / 0.75, 2), 1.4) * 0.6 * exp(-t * 3); int n[] = {62, 69, 74}; for (int i = 0; i < 3; i++) { double x = t - i * 0.08; if (x > 0) s += bell(x, hz(n[i])) * exp(-x * 6); } return s; }); }
    sfx(d, "win", 2.6, 0.75, [](double t) { double s = 0; double at[] = {0, .13, .26, .39, .65, .65, .65, .65}; int n[] = {69, 74, 78, 81, 86, 81, 78, 62};
        for (int i = 0; i < 8; i++) { double x = t - at[i]; if (x > 0) { double f = hz(n[i]); s += (0.6 * tanh(1.5 * sin(2 * PI * f * x)) + bell(x, f)) * min(1.0, x / 0.006) * exp(-x * (i < 4 ? 7 : 2.1)); } } return s; });
    sfx(d, "lose", 1.8, 0.65, [](double t) { double s = 0; double at[] = {0, .22, .44, .72}; int n[] = {69, 67, 65, 62};
        for (int i = 0; i < 4; i++) { double x = t - at[i]; if (x > 0) { double f = hz(n[i]) * (i == 3 ? 1 - 0.02 * sin(2 * PI * 5 * x) * min(1.0, x) : 1); s += (bell(x, f) + 0.5 * sin(PI * f * x)) * exp(-x * (i < 3 ? 6 : 2.6)); } } return s; });
}

// ---------------------------------------------------------------- music
struct Song {
    double bpm; int bars; size_t len; Buf l, r, sendL, sendR, duck;
    Song(double b, int n) : bpm(b), bars(n), len((size_t)llround(n * 4 * 60 / b * SR)), l(len), r(len), sendL(len), sendR(len), duck(len, 1.f) {}
    double beat() const { return 60 / bpm * SR; }
    // Notes that ring past the end wrap to the start, so the loop has no seam.
    void add(double startBeat, const Buf& note, double gain, double pan, double send, bool ducked = false) {
        size_t s = (size_t)llround(startBeat * beat());
        double gl = gain * cos((pan + 1) * PI / 4), gr = gain * sin((pan + 1) * PI / 4);
        for (size_t i = 0; i < note.size(); i++) { size_t k = (s + i) % len; double v = note[i] * (ducked ? duck[k] : 1);
            l[k] += v * gl; r[k] += v * gr; sendL[k] += v * gl * send; sendR[k] += v * gr * send; }
    }
    void pump(double startBeat, double depth) { size_t s = (size_t)llround(startBeat * beat()); size_t n = SR * 0.22; for (size_t i = 0; i < n; i++) duck[(s + i) % len] = min((double)duck[(s + i) % len], 1 - depth * pow(1 - i / (double)n, 1.5)); }
    void finish(const string& path, double targetRms) {
        double wet = 0.9; // small bright room, run twice round the loop so its tail wraps too
        for (int c = 0; c < 2; c++) {
            Buf& in = c ? sendR : sendL; Buf& out = c ? r : l;
            int combs[] = {1557, 1617, 1491, 1422, 1277, 1356}, alls[] = {225, 556, 441};
            vector<Buf> cb, ab; vector<size_t> ci(6), ai(3); vector<double> damp(6);
            for (int x : combs) cb.push_back(Buf(x + c * 23)); for (int x : alls) ab.push_back(Buf(x + c * 23));
            for (int pass = 0; pass < 2; pass++) for (size_t i = 0; i < len; i++) {
                double s = 0;
                for (int k = 0; k < 6; k++) { float& m = cb[k][ci[k]]; double y = m; damp[k] = y * 0.7 + damp[k] * 0.3; m = in[i] * 0.16 + damp[k] * 0.82; s += y; if (++ci[k] >= cb[k].size()) ci[k] = 0; }
                for (int k = 0; k < 3; k++) { float& m = ab[k][ai[k]]; double y = m - s * 0.5; m = s + m * 0.5; s = y; if (++ai[k] >= ab[k].size()) ai[k] = 0; }
                if (pass) out[i] += s * wet;
            }
            // Phone speakers: cut the rumble, lift the top.
            Filter rumble, top; Buf dry = out;
            for (int pass = 0; pass < 2; pass++) for (size_t i = 0; i < len; i++) { double x = rumble.hp(dry[i], 65); out[i] = x + 1.1 * top.hp(x, 2200); }
        }
        double sum = 0; for (size_t i = 0; i < len; i++) sum += l[i] * l[i] + r[i] * r[i];
        double g = targetRms / sqrt(sum / (2 * len));
        for (int c = 0; c < 2; c++) for (auto& s : c ? r : l) { double x = s * g; s = tanh(x * 1.1) / 1.1; }
        writeWav(path, l, &r);
        printf("%s %.1fs\n", path.c_str(), len / SR);
    }
};
Buf make(double seconds, function<double(double)> v) { Buf b((size_t)(seconds * SR)); for (size_t i = 0; i < b.size(); i++) { double t = i / SR; b[i] = v(t) * min(1.0, (seconds - t) / 0.01) * min(1.0, t / 0.001); } return b; }

Buf koto(double midi, double seconds, double bright = 0.5) { // plucked string (Karplus-Strong), tuned with a fractional delay
    double f = hz(midi), period = SR / f - 0.5; int n = (int)period; double frac = period - n;
    Buf line(n + 1), b((size_t)(seconds * SR)); Filter soft; for (auto& x : line) x = soft.lp(rnd(), 1800 + 7000 * bright);
    size_t at = 0; double last = 0, decay = pow(0.001, 1 / (f * seconds * 0.9));
    for (size_t i = 0; i < b.size(); i++) {
        double a = line[at], c = line[(at + 1) % line.size()], y = a * frac + c * (1 - frac);
        double out = (y + last) * 0.5 * decay; last = y; line[at] = out; at = (at + 1) % line.size();
        b[i] = a * min(1.0, (seconds - i / SR) / 0.03) * 1.6;
    }
    return b;
}
Buf kalimba(double midi, double seconds) { double f = hz(midi); return make(seconds, [=](double t) { return (sin(2 * PI * f * t) + 0.35 * sin(2 * PI * f * 5.4 * t) * exp(-t * 40) + 0.2 * sin(2 * PI * f * 2 * t) * exp(-t * 9)) * exp(-t * 5.5); }); }
Buf flute(double midi, double seconds) { double f = hz(midi); Osc a, b2, c; Filter n; return make(seconds, [=](double t) mutable { double v = f * (1 + 0.006 * sin(2 * PI * 5.2 * t) * clamp01(t * 3 - 0.4)); double e = min(1.0, t / 0.05) * min(1.0, (seconds - t) / 0.09);
    return (a.sine(v) + 0.28 * b2.sine(2 * v) + 0.1 * c.sine(3 * v) + 0.12 * n.bp(rnd(), f * 2, 2)) * e; }); }
Buf bass(double midi, double seconds) { double f = hz(midi); Osc a, s; Filter lp; return make(seconds, [=](double t) mutable { double x = a.square(f) * 0.6 + s.sine(f) * 0.9; return lp.lp(x, 420 + 2200 * exp(-t * 16), 0.9) * min(1.0, (seconds - t) / 0.03) * (0.55 + 0.45 * exp(-t * 7)); }); }
Buf pad(const vector<int>& notes, double seconds, double cutoff) {
    vector<double> ph(notes.size() * 3); for (auto& p : ph) p = (rnd() + 1) / 2; Filter lp;
    return make(seconds, [=](double t) mutable { double s = 0; for (size_t i = 0; i < ph.size(); i++) { double f = hz(notes[i / 3]) * (1 + ((int)(i % 3) - 1) * 0.0045); ph[i] += f / SR; ph[i] -= floor(ph[i]); s += 2 * ph[i] - 1; }
        return lp.lp(s / ph.size(), cutoff * (1 + 0.25 * sin(2 * PI * 0.2 * t)), 0.7) * min(1.0, t / 0.25) * min(1.0, (seconds - t) / 0.3) * 2; }); }
Buf kick() { Osc o; return make(0.32, [=](double t) mutable { return o.sine(46 + 150 * exp(-t * 34)) * exp(-t * 11) + 0.25 * rnd() * exp(-t * 300); }); }
Buf taiko(double tune) { Osc o; Filter f; return make(0.7, [=](double t) mutable { return o.sine(tune + tune * 0.7 * exp(-t * 26)) * exp(-t * 6) + 0.45 * f.lp(rnd(), 900) * exp(-t * 30); }); }
Buf clap() { Filter f; return make(0.24, [=](double t) mutable { double e = exp(-t * 22); for (int i = 1; i < 3; i++) if (t > i * 0.011 && t < i * 0.011 + 0.004) e += 0.6; return f.bp(rnd(), 1700, 0.8) * e; }); }
Buf hat(double len) { Filter f; return make(len, [=](double t) mutable { return f.hp(rnd(), 7500) * exp(-t * 5 / len); }); }
Buf wood(double midi) { double f = hz(midi); return make(0.09, [=](double t) { return sin(2 * PI * f * t) * exp(-t * 60) + 0.4 * sin(2 * PI * f * 2.7 * t) * exp(-t * 90); }); }

typedef vector<int> Line; const int o = 0; // o = rest; one entry per eighth note
int hold(const Line& m, size_t i) { int n = 1; while (i + n < m.size() && m[i + n] == o && n < 4) n++; return n; }
void melody(Song& s, int bar, const Line& m, function<void(double at, int note, int eighths)> play) { for (size_t i = 0; i < m.size(); i++) if (m[i]) play(bar * 4 + i * 0.5, m[i], hold(m, i)); }

void runSong(const string& d) { // D major, bright and driving
    seed = 7; Song s(132, 32);
    int root[] = {38, 45, 47, 43}, rootB[] = {43, 45, 47, 45};
    vector<vector<int>> chord = {{62, 66, 69}, {61, 64, 69}, {62, 66, 71}, {62, 67, 71}}, chordB = {{62, 67, 71}, {61, 64, 69}, {62, 66, 71}, {61, 64, 69}};
    Line a = {74,o,78,o,81,o,78,81, 83,o,81,o,78,o,76,o, 74,o,78,o,81,o,83,86, 83,o,81,o,o,o,o,o,
              74,o,78,o,81,o,78,81, 83,o,86,o,83,o,81,o, 78,o,81,o,78,76,74,o, 76,o,74,o,o,o,o,o};
    Line b = {86,o,o,83,o,o,81,o, 81,o,o,78,o,o,76,o, 78,o,o,81,o,o,83,o, 81,o,o,o,76,78,81,o,
              86,o,o,83,o,o,86,o, 88,o,o,86,o,o,81,o, 83,o,81,o,78,o,76,o, 76,o,78,o,81,o,o,o};
    for (int bar = 0; bar < 32; bar++) for (int q = 0; q < 4; q++) s.pump(bar * 4 + q, 0.45);
    for (int bar = 0; bar < 32; bar++) {
        int part = bar / 8, c = bar % 4; bool B = part == 2; bool fill = bar % 8 == 7;
        auto& ch = B ? chordB[c] : chord[c]; int rt = B ? rootB[c] : root[c];
        for (int q = 0; q < 4; q++) {
            if (!(fill && q == 3)) s.add(bar * 4 + q, kick(), 0.58, 0, 0.03);
            if (q % 2) s.add(bar * 4 + q, clap(), 0.42, 0.05, 0.3);
            s.add(bar * 4 + q + 0.5, hat(0.12), 0.42, 0.3, 0.05);
            for (int h = 0; h < 4; h++) s.add(bar * 4 + q + h * 0.25, hat(0.04), h % 2 ? 0.12 : 0.2, -0.3, 0.02);
        }
        if (fill) for (int i = 0; i < 6; i++) s.add(bar * 4 + 2.5 + i * 0.25, taiko(120 - i * 9), 0.32 + i * 0.05, -0.4 + i * 0.16, 0.25);
        int pattern[] = {0, -1, 0, 12, -1, 0, 7, 12};
        for (int e = 0; e < 8; e++) if (pattern[e] >= 0) s.add(bar * 4 + e * 0.5, bass(rt + pattern[e], 60 / 132.0 * 0.46), 0.26, 0, 0, true);
        s.add(bar * 4, pad(ch, 4 * 60 / 132.0 + 0.2, part == 0 ? 1500 : 2600), 0.32, 0, 0.4, true);
        for (int i = 0; i < 16; i++) if (part || i % 2 == 0) { int n = ch[i % 3] + 12 * ((i / 3) % 2); s.add(bar * 4 + i * 0.25, kalimba(n, 0.4), i % 4 ? 0.13 : 0.19, i % 2 ? 0.55 : -0.55, 0.35); }
    }
    auto pluck = [&](double g) { return [&s, g](double at, int n, int e) { s.add(at, koto(n, 0.5 + e * 0.18, 0.75), g, -0.12, 0.3); }; };
    melody(s, 0, a, pluck(0.5)); melody(s, 8, a, pluck(0.5)); melody(s, 16, b, pluck(0.42)); melody(s, 24, a, pluck(0.5));
    auto blow = [&](double g, int up) { return [&s, g, up](double at, int n, int e) { s.add(at, flute(n + up, e * 0.5 * 60 / 132.0 * 0.95), g, 0.18, 0.45); }; };
    melody(s, 16, b, blow(0.13, 0)); melody(s, 24, a, blow(0.11, 0));
    s.finish(d + "/Music/run.wav", 0.15);
}
void menuSong(const string& d) { // same key and family of tunes, at rest
    seed = 11; Song s(92, 16);
    int root[] = {38, 47, 43, 45}; vector<vector<int>> chord = {{62, 66, 69, 73}, {62, 66, 69, 71}, {62, 66, 67, 71}, {61, 64, 69, 71}};
    Line a = {78,o,o,81,o,o,78,o, 76,o,74,o,o,o,o,o, 74,o,o,78,o,o,81,o, 76,o,o,o,o,o,69,71,
              74,o,o,78,o,o,81,o, 83,o,81,o,78,o,o,o, 79,o,o,78,o,o,74,o, 76,o,o,o,o,o,o,o};
    for (int bar = 0; bar < 16; bar++) {
        int c = bar % 4; auto& ch = chord[c];
        s.add(bar * 4, pad(ch, 4 * 60 / 92.0 + 0.4, 850), 0.5, 0, 0.6);
        s.add(bar * 4, bass(root[c], 1.1), 0.3, 0, 0.05); s.add(bar * 4 + 2.5, bass(root[c] + 12, 0.5), 0.18, 0, 0.05);
        for (int i = 0; i < 8; i++) s.add(bar * 4 + i * 0.5, kalimba(ch[(i * 3) % 4] + (i % 2 ? 12 : 0), 0.9), 0.12, i % 2 ? 0.5 : -0.5, 0.5);
        if (bar >= 8) { s.add(bar * 4, kick(), 0.3, 0, 0.05); s.add(bar * 4 + 2.5, kick(), 0.2, 0, 0.05); for (int i = 0; i < 4; i++) s.add(bar * 4 + i + 0.5, hat(0.06), 0.07, 0.3, 0.1); s.add(bar * 4 + 1, wood(83), 0.12, 0.4, 0.4); s.add(bar * 4 + 3, wood(79), 0.12, 0.4, 0.4); }
    }
    for (int p = 0; p < 2; p++) melody(s, p * 8, a, [&](double at, int n, int e) { s.add(at, koto(n, 1.0 + e * 0.35, 0.45), 0.42, -0.1, 0.5); });
    melody(s, 8, a, [&](double at, int n, int e) { s.add(at, flute(n, e * 0.5 * 60 / 92.0 * 0.95), 0.08, 0.2, 0.6); });
    s.finish(d + "/Music/menu.wav", 0.10);
}
void fightSong(const string& d) { // D minor with the flat second and sixth: danger, big drums
    seed = 23; Song s(150, 24);
    int root[] = {38, 38, 34, 33}; vector<vector<int>> chord = {{62, 65, 69}, {62, 65, 69}, {62, 65, 70}, {61, 64, 69}};
    Line a = {74,o,74,77,o,74,o,81, 82,o,81,o,77,o,76,o, 74,o,77,o,82,o,81,o, 81,o,79,o,76,o,73,o,
              74,o,74,77,o,74,o,81, 82,o,81,o,86,o,o,o, 82,o,81,o,77,o,74,o, 73,o,76,o,81,o,o,o};
    for (int bar = 0; bar < 24; bar++) for (int q = 0; q < 4; q++) s.pump(bar * 4 + q, 0.4);
    double hits[] = {0, 0.75, 1.5, 2, 2.75, 3.5};
    for (int bar = 0; bar < 24; bar++) {
        int c = bar % 4, part = bar / 8; auto& ch = chord[c];
        for (int q = 0; q < 4; q++) { s.add(bar * 4 + q, kick(), 0.58, 0, 0.03); if (q % 2) s.add(bar * 4 + q, clap(), 0.45, 0, 0.3); for (int h = 0; h < 4; h++) s.add(bar * 4 + q + h * 0.25, hat(h == 2 ? 0.1 : 0.04), h == 2 ? 0.38 : 0.18, 0.3, 0.03); }
        for (int i = 0; i < 6; i++) s.add(bar * 4 + hits[i], taiko(i % 3 ? 98 : 72), i % 3 ? 0.28 : 0.4, i % 2 ? 0.4 : -0.4, 0.25);
        if (bar % 8 == 7) for (int i = 0; i < 8; i++) s.add(bar * 4 + 2 + i * 0.25, taiko(80 + i * 8), 0.25 + i * 0.045, i % 2 ? 0.5 : -0.5, 0.3);
        int pattern[] = {0, 0, 12, 0, 0, 10, 12, 0, 0, 0, 12, 0, 3, 0, 5, 7}; if (c == 3) { pattern[5] = 7; pattern[12] = 4; }
        for (int i = 0; i < 16; i++) s.add(bar * 4 + i * 0.25, bass(root[c] + pattern[i], 60 / 150.0 * 0.23), 0.25, 0, 0, true);
        s.add(bar * 4, pad(ch, 4 * 60 / 150.0 + 0.15, 2100 + part * 500), 0.34, 0, 0.35, true);
        if (part) for (int i = 0; i < 16; i++) s.add(bar * 4 + i * 0.25, kalimba(ch[i % 3] + 12, 0.25), 0.08, i % 2 ? 0.6 : -0.6, 0.3);
    }
    for (int p = 0; p < 3; p++) melody(s, p * 8, a, [&](double at, int n, int e) { s.add(at, koto(n, 0.45 + e * 0.15, 0.95), 0.5, -0.1, 0.25); if (p == 2) s.add(at, koto(n - 12, 0.45 + e * 0.15, 0.8), 0.3, 0.2, 0.25); });
    melody(s, 16, a, [&](double at, int n, int e) { s.add(at, flute(n, e * 0.5 * 60 / 150.0 * 0.95), 0.12, 0.2, 0.4); });
    s.finish(d + "/Music/fight.wav", 0.16);
}
int main(int n, char** v) { string d = n > 1 ? v[1] : "."; makeSfx(d); runSong(d); menuSong(d); fightSong(d); }
