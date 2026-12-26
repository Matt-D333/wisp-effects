// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
// Original motion artwork for Wisp. Offline scene-linear light painting.
// Build with g++ -O3 -std=c++17 -fopenmp -ffp-contract=off forge.cpp -o forge
// Distances are in DIPs, time in normalized phases. No external textures.
#include <algorithm>
#include <array>
#include <cmath>
#include <cstdint>
#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <iterator>
#include <stdexcept>
#include <string>
#include <unordered_map>
#include <vector>
using namespace std;
constexpr float pi = 3.141592654f, tau = 2 * pi;

float sat(float t)
{
    return clamp(t, 0.f, 1.f);
}

float sq(float x)
{
    return x * x;
}

float smooth(float a, float b, float x)
{
    x = sat((x - a) / (b - a));
    return x * x * (3 - 2 * x);
}

float out(float t)
{
    t = 1 - sat(t);
    return 1 - t * t * t;
}

float bell(float x, float c, float w)
{
    return expf(-sq((x - c) / w));
}

float pulse(float x, float t0, float peak, float tail, float end)
{
    return smooth(t0, peak, x) * smooth(end, tail, x);
}

float mod1(float x)
{
    return x - floorf(x);
}

float noiseHash(int n)
{
    uint32_t v = (uint32_t)n + 0x9e3779b9u;
    v = (v ^ (v >> 16)) * 0x21f0aaad;
    v = (v ^ (v >> 15)) * 0x735a2d97;
    return float((v ^ (v >> 15)) >> 8) / 16777216.f;
}

float rnd(int n, int seed = 0)
{
    return noiseHash(1234 + 73 * n + seed * 9781);
}

float sym(int n, int seed = 0)
{
    return 2 * rnd(n, seed) - 1;
}

struct V
{
    float x = 0, y = 0;

    V operator+(V b) const
    {
        return {x + b.x, y + b.y};
    }

    V operator-(V b) const
    {
        return {x - b.x, y - b.y};
    }

    V operator*(float w) const
    {
        return {x * w, y * w};
    }

    float len() const
    {
        return sqrtf(x * x + y * y);
    }

    V rot(float a) const
    {
        return {x * cosf(a) - y * sinf(a), x * sinf(a) + y * cosf(a)};
    }

    V perp() const
    {
        return {-y, x};
    }
};

V polar(float r, float a)
{
    return {r * cosf(a), r * sinf(a)};
}

struct C
{
    float r = 0, g = 0, b = 0;

    C operator*(float w) const
    {
        return {r * w, g * w, b * w};
    }

    C operator+(C b) const
    {
        return {r + b.r, g + b.g, this->b + b.b};
    }

    void operator+=(C other)
    {
        r += other.r;
        g += other.g;
        b += other.b;
    }
};

template <class T> T mix(T a, T b, float t)
{
    return a * (1 - t) + b * t;
}

constexpr C violet{.53f, .086f, 1.8f}, ice{.055f, 1.18f, 1.9f}, blue{.058f, .22f, 1.68f},
    lavender{.78f, .44f, 1.9f}, pink{1.43f, .085f, .55f}, rose{1.68f, .23f, .28f}, jade{.056f, 1.58f, .91f},
    amber{1.85f, .48f, .034f}, sun{1.78f, 1.07f, .28f}, gold{1.92f, .89f, .12f}, pale{1.46f, 1.26f, .95f},
    opal{.95f, 1.14f, 1.44f};

float noise(float x, float y)
{
    int i = floorf(x), j = floorf(y);
    float a = x - i, b = y - j;
    a = a * a * (3 - 2 * a);
    b = b * b * (3 - 2 * b);
    int k = i + 1097 * j;
    return mix(mix(noiseHash(k), noiseHash(k + 1), a), mix(noiseHash(k + 1097), noiseHash(k + 1098), a), b);
}

float fBm(float x, float y)
{
    float sum = 0, m = .52f;
    for (int i = 0; i < 5; i++)
    {
        sum += m * (noise(x, y) - .5f);
        float u = 1.72f * x + 1.11f * y + 13;
        y = -1.11f * x + 1.72f * y + 19;
        x = u;
        m *= .56f;
    }
    return sum;
}

// A soft, finite kernel avoids hard cutoffs as a filament fades to subpixel width.
float lut[4097];

void prepare()
{
    for (int i = 0; i <= 4096; i++)
        lut[i] = sq(1.f - i / 4096.f) * expf(-i * .00128f);
}

struct Surface
{
    int w, h;
    vector<C> p;

    Surface(int w, int h) : w(w), h(h), p(w * h) {}

    C bilinear(float x, float y) const
    {
        x = clamp(x, 0.f, w - 1.001f);
        y = clamp(y, 0.f, h - 1.001f);
        int i = int(x) + int(y) * w;
        return mix(mix(p[i], p[i + 1], x - int(x)), mix(p[i + w], p[i + w + 1], x - int(x)), y - int(y));
    }

    Surface half() const
    {
        Surface r(w / 2, h / 2);
        for (int y = 0; y < r.h; y++)
            for (int x = 0; x < r.w; x++)
            {
                int i = 2 * x + 2 * y * w;
                r.p[y * r.w + x] = (p[i] + p[i + 1] + p[i + w] + p[i + w + 1]) * .25f;
            }
        return r;
    }

    void blur()
    {
        vector<C> tmp(p.size());
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                C v = p[i] * .375f;
                for (int j = 1; j <= 2; j++)
                    v += (p[y * w + min(w - 1, x + j)] + p[y * w + max(0, x - j)]) * (j == 1 ? .25f : .0625f);
                tmp[i] = v;
            }
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                C v = tmp[i] * .375f;
                for (int j = 1; j <= 2; j++)
                    v += (tmp[min(h - 1, y + j) * w + x] + tmp[max(0, y - j) * w + x]) *
                         (j == 1 ? .25f : .0625f);
                p[i] = v;
            }
    }
};

struct Paint
{
    int w, h;
    float dpi, t, fade = 1, innerGap = 0;
    Surface ink;

    Paint(int width, int height, float density, float u) : w(width), h(height), dpi(density), t(u), ink(w, h)
    {
    }

    void dot(V p, float radius, C colour, float energy)
    {
        if (energy < .00003f || radius < .002f)
            return;
        float x = w * .5f - .5f + p.x * dpi, y = h * .5f - .5f + p.y * dpi;
        float a = radius * dpi;
        float size = sqrtf(a * a + .23f);
        C weight = colour * (energy * sq(a / size));
        float reach = 2.65f * size, inv = 4095 / sq(reach);
        int lx = max(0, (int)ceilf(x - reach)), hx = min(w - 1, (int)floorf(x + reach));
        int ly = max(0, (int)ceilf(y - reach)), hy = min(h - 1, (int)floorf(y + reach));
        for (int j = ly; j <= hy; j++)
        {
            C *row = &ink.p[j * w];
            float dy = sq(j - y);
            for (int i = lx; i <= hx; i++)
            {
                int k = int((sq(i - x) + dy) * inv);
                if (k < 4096)
                    row[i] += weight * lut[k];
            }
        }
    }

    // Integrate Gaussians smoothly along the path. Energy is conserved as it narrows.
    void ray(V a, V b, float radius, C colour, float e, float ee)
    {
        if ((e < .0001f && ee < .0001f) || radius <= .01f)
            return;
        float len = (b - a).len();
        int n = max(1, (int)ceilf(len / max(radius * .98f, .63f / dpi)));
        float step = len / n;
        float power = step / (1.66f * radius);
        for (int i = 0; i < n; i++)
        {
            float u = (i + .5f) / n;
            dot(mix(a, b, u), radius, colour, mix(e, ee, u) * power);
        }
    }

    void ray(V a, V b, float radius, C colour, float e)
    {
        ray(a, b, radius, colour, e, e);
    }

    void firefly(V p, float r, C c, float e)
    {
        if (e < .001f)
            return;
        dot(p, r * 3.15f, c, e * .081f);
        dot(p, r, c, e * 1.28f);
        dot(p, r * .61f, opal, e * .79f);
    }

    void glint(V p, float r, C c, float e, float angle = 0.f)
    {
        if (e < .001f)
            return;
        firefly(p, r * .135f, c, e * 2.25f);
        for (int j = 0; j < 4; j++)
        {
            V d = polar(r * (j & 1 ? .36f : 1.12f), angle + j * pi * .5f);
            ray(p, p + d, .37f, c, e * (j & 1 ? .6f : 1.4f), 0);
        }
    }

    void burst(V p, float r, C c, float e, float tilt = 0)
    {
        dot(p, r * .52f, c, .037f * e);
        dot(p, r * .22f, c, .155f * e);
        dot(p, r * .075f, c, .96f * e);
        glint(p, r * .5f, c, 1.45f * e, tilt);
        for (int j : {-1, 1})
        {
            V end = p + polar(j * r, tilt);
            ray(p, end, 1.5f, c, .30f * e, 0);
            ray(p, end, .43f, c, .76f * e, 0);
        }
    }

    void arc(V p, float r, float a, float b, float width, C c, float e, int taper = 0)
    {
        if (e < .0001f)
            return;
        int n = clamp((int)(fabsf(a - b) * r * .48f), 8, 310);
        V last = p + polar(r, a);
        for (int j = 1; j <= n; j++)
        {
            float z = (float)j / n, ang = mix(a, b, z);
            V now = p + polar(r, ang);
            float k = taper == 0 ? 1.f : taper == 1 ? smooth(0, 1, z) : sinf(pi * z);
            ray(last, now, width, c, e * k);
            last = now;
        }
    }

    void dust(V p, V v, float radius, C tint, float e)
    {
        if (e < .0001f)
            return;
        ray(p - v, p, .41f * radius, tint, 0, e * .82f);
        firefly(p, radius, tint, e);
    }

    // Folds of fine turbulent smoke. Each strand of a ribbon shares the same flow,
    // but has its own offset, temperature, density variation and decay envelope.
    template <typename F>
    void silk(F path, int n, int hairs, float spread, C a, C b, float gain, float sway, float seed,
              bool bright = true)
    {
        if (gain < .001f)
            return;
        vector<V> mid(n + 1), normal(n + 1);
        vector<float> wave(n + 1), welts(n + 1);
        for (int j = 0; j <= n; j++)
            mid[j] = path(float(j) / n);
        for (int j = 0; j <= n; j++)
        {
            float s = float(j) / n;
            V tangent = mid[min(n, j + 1)] - mid[max(0, j - 1)];
            normal[j] = tangent.perp() * (1 / max(.0001f, tangent.len()));
            wave[j] = sinf(14 * s + sway + seed) * .55f + .43f * sinf(7 * s - seed * .57f - sway * .55f);
            welts[j] = .08f + sq(.84f * wave[j] + .23f) * .98f;
        }
        for (int i = 0; i < hairs; i++)
        {
            int index = int(seed * 120) + i + 1;
            float k = sym(index), shift = sym(index, 2), tint = rnd(index, 3);
            C c = mix(a, b, tint);
            V prev = {};
            for (int j = 0; j <= n; j++)
            {
                float s = float(j) / n;
                float h = sinf(pi * s), flow = sinf(17 * s + 3 * k + sway * 1.34f + seed);
                float y = spread *
                          (wave[j] * .28f + k * welts[j] + shift * .17f * flow +
                           .16f * sinf(8.2f * s + shift * 2 + k * 2.45f + sway * .7f)) *
                          h;
                V pt = mid[j] + normal[j] * y;
                float thick = .58f + .42f * sinf(24 * s + sway + shift * 79);
                float w = (.11f + .35f * rnd(index, 4)) * (.65f + .35f * thick);
                float power = gain * (.21f + .8f * thick) * (.4f + .6f * tint) * h;
                if (j)
                    ray(prev, pt, w, c, power);
                prev = pt;
            }
        }
        for (int j = 1; j <= n; j++)
        {
            float s = float(j) / n, h = sinf(pi * s);
            float e = gain * h * (.63f + .37f * sinf(18 * s + sway + seed));
            C c = mix(a, b, s);
            ray(mid[j - 1], mid[j], 1.65f + spread * .13f, c, e * .18f);
            if (bright)
                ray(mid[j - 1], mid[j], .36f, c, e * 2.2f);
        }
    }

    template <typename F> void smoke(float radius, F sample)
    {
        // Evaluate the continuous haze on a coarser lattice and integrate before bloom.
        Surface haze(w / 3, h / 3);
        for (int j = 0; j < haze.h; j++)
            for (int i = 0; i < haze.w; i++)
            {
                V p{(i + .5f - haze.w * .5f) * 3 / dpi, (j + .5f - haze.h * .5f) * 3 / dpi};
                float d = p.len();
                if (d > radius)
                    continue;
                haze.p[j * haze.w + i] = sample(p, d) * smooth(radius, radius * .83f, d);
            }
        for (int j = 0; j < h; j++)
            for (int i = 0; i < w; i++)
                ink.p[j * w + i] += haze.bilinear((i + .5f) / 3 - .5f, (j + .5f) / 3 - .5f);
    }

    void transfer(bool release);
    void timepiece();
    void enchant();
    void lightning();
    void gateway();
    void mote();
    void wisp(int k);

    void scene(int index)
    {
        switch (index)
        {
        case 0:
            transfer(false);
            break;
        case 1:
            transfer(true);
            break;
        case 2:
            timepiece();
            break;
        case 3:
            enchant();
            break;
        case 4:
            lightning();
            break;
        case 5:
            gateway();
            break;
        case 6:
            mote();
            break;
        default:
            if (index >= 7 && index < 13)
                wisp(index - 7);
            else
                throw runtime_error("unknown film");
        }
    }
};

// Threads of light converge off the hot spot. The small captured knot is
// carried by the pointer, then opens into two narrow sprays on paste.
void Paint::transfer(bool release)
{
    const float arrive = smooth(.01f, .80f, t), outward = out(t * .98f);
    const float h = pulse(t, 0, release ? .12f : .20f, release ? .45f : .57f, .98f);
    const float strike = bell(t, release ? .17f : .665f, release ? .115f : .14f);
    const float opening = release ? outward : 1 - arrive;
    const float twist = release ? -.83f : 1.04f;
    const V core = release ? V{6, -5} : V{14, -14};
    const C opalBlue = mix(ice, lavender, .42f);
    const C cool = release ? mix(jade, ice, .43f) : opalBlue;
    fade = smooth(0, release ? .14f : .245f, t) * smooth(1, .76f, t);
    // Leave a hollow through the centre. The enclosing sweep tilts over
    // the caret instead of drawing an opaque ring around it.
    for (int j = 0; j < 4; j++)
    {
        const float sgn = j % 2 ? 1.f : -1.f;
        const float base = (j / 2) * pi - .73f + .91f * (j % 2);
        float bend = base + twist * (.9f * opening - .48f);
        auto current = [&](float u) {
            float slide = release ? mix(.56f * smooth(.12f, .96f, t), 1.f, u) : mix(1.f, .12f, u);
            float r = 4 + opening * slide * (47 + 7 * sym(j, 4));
            float theta = bend + twist * slide * 1.34f + .069f * sinf(6 * u + 5 * t + 2 * j);
            V p = polar(r, theta);
            p.y *= .76f;
            return core + p.rot(-.43f) + V{sgn * (release ? 5.f : 1.6f), -sgn * 2.7f} * opening;
        };
        float wave = h * (j % 2 ? .61f : .95f) * (release ? smooth(1, .30f, t) : smooth(.82f, .56f, t));
        C body = j % 2 ? violet : mix(blue, violet, .37f);
        C head = j % 2 ? lavender : cool;
        silk(current, 127, 18, 6.7f + 2.4f * rnd(j), body, head, .73f * wave, 7 * t, 1.2f + j);
        V prev = current(.015f);
        for (int i = 1; i <= 75; i++)
        {
            float u = i / 75.f;
            V p = current(u) + polar(2.1f * sinf(pi * u), bend + pi * (.3f + u));
            float l = wave * sinf(pi * u);
            ray(prev, p, .238f, mix(sun, opal, .33f),
                l * (.12f + 1.75f * bell(u, mod1(t * 1.25f + .36f * j), .16f)));
            prev = p;
        }
        if (j % 2 == 0)
            glint(current(.92f), 4.15f, opal, wave * 1.18f, -.21f);
        for (int i = 0; i < 24; i++)
        {
            int id = j * 27 + i;
            float u = mod1(rnd(id, 18) + t * (.60f + .42f * rnd(id, 7)));
            float f = powf(rnd(id, 6), 3);
            V pt = current(u) + polar((1 + 6 * rnd(id, 9)) * opening, rnd(id, 4) * tau + .8f * t);
            V v = (current(u) - current(max(0.f, u - .046f))) * .62f;
            dust(pt, v, .26f + .34f * f, i % 7 == 0 ? gold : head,
                 wave * (.45f + 1.85f * f) * sq(sinf(u * pi)));
        }
    }
    for (int side : {-1, 1})
    {
        float a = 3 * t * twist + (side < 0 ? pi : 0.f);
        float radius = 5 + opening * (release ? 16 : 6);
        arc(core, radius, a, a + 1.97f, .34f, side < 0 ? sun : cool, h * .86f, 2);
        firefly(core + polar(radius, a + 1.57f), .77f, side < 0 ? gold : opal, h * .98f);
    }
    glint(core, 4 + 5 * strike, cool, .28f * h + 1.05f * strike, -.4f);
    dot(core, 5.5f, cool, .106f * strike);
}

// A pair of counter-rotating scales and one long, chased brass hand.
// The dial lifts away in the same direction as the returning trail.
void Paint::timepiece()
{
    const float show = pulse(t, .0f, .195f, .51f, .985f);
    const float progress = smooth(.03f, .9f, t);
    const float hand = -1.23f - tau * (1.16f * progress + .11f * t);
    const float R = 18 + 9 * out(t / .32f) - 2 * smooth(.60f, .95f, t);
    const V o = {3, -3};
    fade = smooth(0, .19f, t) * smooth(1, .81f, t);
    const C steel = mix(ice, lavender, .52f), brass = mix(sun, pale, .26f);
    for (int side : {-1, 1})
    {
        float s = hand + (side < 0 ? pi : 0.f);
        auto ribbon = [&](float u) {
            float a = s + (1 - u) * 3.66f;
            float r = R + 4.2f + (1 - u) * (3.2f + 8 * progress) + 1.85f * sinf(a * 3 - 4 * t);
            return o + polar(r, a);
        };
        silk(ribbon, 156, 16, 7, violet, side < 0 ? ice : lavender, .65f * show, 6 * t, side + 4.f);
        glint(ribbon(.94f), 4.25f, side < 0 ? ice : pale, show, -.23f);
        float a = .37f + side * 1.57f + .58f * progress;
        arc(o, R + 1.7f, a, a + 2.84f, .24f, lavender, show * 1.1f, 2);
        arc(o, R - 3.7f, a, a + 2.19f, .28f, brass, show * .85f, 2);
    }
    for (int i = 0; i < 48; i++)
    {
        float a = i * tau / 48 - .21f * progress;
        float hi = .47f + .53f * sq(cosf((a - hand) * .5f)), e = show * (i % 4 ? 1.00f : 2.15f) * hi;
        ray(o + polar(R - (i % 4 ? 1.33f : 3.84f), a), o + polar(R, a), i % 4 ? .24f : .38f,
            i % 4 ? steel : brass, e);
        if (i % 12 == 0)
        {
            V top = o + polar(R + 2, a);
            glint(top, 3.5f, sun, .88f * show, a);
            for (int s : {-1, 1})
                ray(top, o + polar(R - 1, a + s * .086f), .32f, brass, show * .93f);
        }
    }
    for (int k = 0; k < 2; k++)
    {
        float a = k == 0 ? hand : -.65f + .29f * hand, len = R * (k == 0 ? .79f : .51f);
        C c = k == 0 ? brass : steel;
        ray(o + polar(len * .18f, a), o + polar(len, a), .46f, c, show * .81f, show * 1.8f);
        arc(o, len, a + 2.2f, a, .29f, c, show * 1.04f, 1);
        glint(o + polar(len, a), k ? 3.4f : 5.f, c, show, .24f);
    }
    for (int j = 0; j < 74; j++)
    {
        float f = mod1(rnd(j) + .68f * t), q = rnd(j, 3) * tau + hand * (.32f + .27f * rnd(j, 7));
        V v = polar(R + 3 + (1 - f) * (11 + 7 * rnd(j, 8)), q);
        dust(o + v, v.perp() * (-.077f), .24f + .38f * rnd(j, 4), j % 5 ? lavender : sun,
             show * sq(sinf(pi * f)) * (.5f + 1.6f * rnd(j, 6)));
    }
    firefly(o, .86f, brass, 1.1f * show);
}

// Two lines of gold leaf fold over each other and lock with a star.
// The open centre stays readable while the seal peels away into sparks.
void Paint::enchant()
{
    const float press = smooth(.01f, .31f, t), impact = bell(t, .34f, .087f);
    float age = sat((t - .315f) / .685f);
    const V o = {5, -6 - 4 * (1 - press)};
    const float turn = -.27f + .27f * press + .17f * age;
    const float R = 22 + 10 * (1 - press) - 1.6f * impact + 4 * age;
    const float e = pulse(t, 0, .23f, .5f, .89f);
    const float metal = e + .32f * impact;
    const C brass = mix(gold, pale, .19f), cool = mix(lavender, ice, .20f);
    fade = smooth(0, .11f, t) * smooth(1, .75f, t);
    for (int side : {-1, 1})
    {
        float base = turn + (side < 0 ? pi : 0.f);
        auto vine = [&](float u) {
            float a = base + (u - .07f) * 3.6f;
            float r = R + 3 + (2.1f + age * 8) * sinf(4 * a + age * 4) + 9 * age;
            return o + polar(r, a);
        };
        silk(vine, 139, 13, 4 + age * 7, violet, side < 0 ? lavender : brass, .53f * metal, 7 * t,
             side + 24.2f);
        arc(o, R, base + .22f, base + pi - .22f, .37f, brass, metal * 1.32f, 2);
        arc(o, R - 1.64f, base + .05f, base + pi - .05f, .23f, opal, metal * .77f, 2);
    }
    for (int k = 0; k < 4; k++)
    {
        float base = turn + k * .5f * pi;
        for (int s : {-1, 1})
        {
            V last = o + polar(6, base);
            for (int j = 1; j <= 66; j++)
            {
                float u = j / 66.f;
                float r = R * (.275f + u * .71f + .058f * sinf(u * 2 * pi));
                float theta = base + s * (.44f * sinf(u * pi) + .125f * sinf(2 * tau * u));
                V pt = o + polar(r, theta);
                float hot = .58f + bell(u, mod1(t * 1.57f + .28f * k), .22f);
                ray(last, pt, .34f, s < 0 ? brass : pale, metal * hot);
                last = pt;
            }
        }
        glint(o + polar(R, base), 4.17f + 1.5f * impact, brass, metal * 1.04f, base);
        for (int i = 0; i < 6; i++)
        {
            float a = base + .41f + i * .15f;
            firefly(o + polar(R - 4.6f, a), i % 2 ? .32f : .47f, i % 2 ? cool : sun, metal * .9f);
        }
        V tip = o + polar(R * .94f, base + .7854f);
        ray(o + polar(R * .59f, base + .7854f), tip, .41f, cool, metal * 1.15f);
        firefly(tip, .62f, opal, metal * 1.3f);
    }
    if (age > 0)
    {
        float wave = out(age * 1.45f);
        for (int k = 0; k < 4; k++)
        {
            float a = turn + pi * .5f * k + age * .7f;
            arc(o, R + 20 * wave, a, a + 1.22f, .36f, k % 2 ? brass : cool, .73f * e * (1 - wave), 2);
        }
        for (int j = 0; j < 94; j++)
        {
            float u = sat((age - rnd(j) * .13f) / (.55f + .29f * rnd(j, 4)));
            float a = tau * rnd(j, 7) + u * .20f;
            V p = o + polar(20 + (7 + rnd(j, 2) * 17) * out(u), a) + V{.7f, 5.f} * (u * u);
            float heat = pulse(u, 0, .10f, .24f, .96f) * (.44f + 1.83f * sq(rnd(j, 9)));
            dust(p, polar((1 - u) * 3.6f, a), .22f + .43f * rnd(j, 8), j % 4 ? sun : cool, heat);
        }
    }
    glint(o, 5.4f + 5.2f * impact, pale, .55f * e + .72f * impact, turn);
    dot(o, 11, lavender, .045f * impact);
}

// A moving pair of leaders. The conducting paths stay put while the
// light runs through them. Reversing the scroll mirrors only the Y axis.
void Paint::lightning()
{
    innerGap = 3.6f;
    // Continuous scrolling renews this pass just before its last frame.
    fade = .96f * pulse(t, 0, .104f, .64f, .941f);
    for (int side : {-1, 1})
    {
        int seed = side < 0 ? 19 : 71;
        float u = (t - (side < 0 ? 0.f : .097f)) / .69f;
        if (u <= 0)
            continue;
        float tip = u + .045f * u * u;
        C colour = side < 0 ? mix(ice, violet, .28f) : mix(violet, lavender, .58f);
        auto channel = [&](float f) {
            float sway = sinf(f * 13 + seed + 2.1f * t) + .56f * sinf(f * 26 - 5 * t);
            return V{side * (13.f + 2.5f * sway), -69.f + 138.f * f};
        };
        auto leader = [&](int i) {
            V p = channel(i / 64.f);
            float coarse = sym(i / 4, seed + 3), fine = sym(i, seed);
            return p + V{side * (1.89f * coarse + 1.67f * fine), .75f * sym(i, 241 + seed)};
        };
        auto strength = [&](float f) {
            return pulse(tip - f, -.016f, .051f, .18f, .67f) *
                   pulse(f, -.05f, .102f, .85f, 1.015f);
        };

        // Two ribbons unravel behind the white core. Their shadows and
        // little glints make the twist visible against a light document.
        for (int j : {-1, 1})
        {
            auto winding = [&](float f) {
                float a = f * 21.1f - tip * 6.f + seed;
                return channel(f) + V{side * (2.5f + j * 6.4f * sinf(a)), 3.2f * j * cosf(a)};
            };
            V prev = winding(0);
            for (int i = 1; i <= 80; i++)
            {
                float f = i / 80.f, near = .5f + .5f * j * cosf(f * 21.1f - tip * 6.f + seed);
                V p = winding(f);
                float e = strength(f) * (.36f + .84f * near) * smooth(0, .15f, tip - f);
                C tint = j < 0 ? colour : mix(sun, pale, .24f);
                ray(prev, p, .93f, violet, .114f * e);
                ray(prev, p, .30f, tint, 1.39f * e);
                if (i % 11 == 3)
                    firefly(p, .97f, tint, e * 1.36f);
                prev = p;
            }
        }
        for (int i = 0; i < 64; i++)
        {
            float f = (i + .5f) / 64.f;
            float e = strength(f), age = tip - f;
            if (e < .001f)
                continue;
            V a = leader(i), b = leader(i + 1);
            float spark = bell(age, .081f, .08f);
            float core = e * (.53f + 1.18f * spark + .29f * bell(age, .35f, .07f));
            ray(a, b, 3.24f, violet, .061f * e);
            ray(a, b, 1.27f, colour, .33f * e);
            ray(a, b, .56f, colour, 1.86f * core);
            ray(a, b, .29f, opal, 2.4f * core);
            if (i % 6 != 2)
                continue;

            // Each fork splits at a real kink. As it drains, the outer
            // tips shed flecks which trail in the same direction.
            float reach = 4.5f + 4.5f * rnd(i, seed + 12);
            float fork = pulse(age, 0, .103f, .24f, .52f) * e;
            float spread = smooth(-.026f, .176f, age);
            V p = a;
            for (int j = 1; j <= 7; j++)
            {
                float v = j / 7.f;
                V q = a + V{side * (reach * v + 1.73f * sym(j, i + seed)),
                            v * (8 + 13 * rnd(i, seed + 71)) + 1.13f * sym(i, j)} * spread;
                float gain = fork * (1.14f - v);
                ray(p, q, .91f, violet, .47f * gain);
                ray(p, q, .34f, i % 5 ? colour : pale, 2.56f * gain);
                if (j == 4)
                    ray(p, p + V{side * 4.3f, -3.8f} * spread, .34f, lavender, gain, 0);
                p = q;
            }
            dust(p, {.37f * side, 1.8f}, .61f, sun, 1.23f * fork);
            glint(a, 2.48f + 2.7f * spark, opal, .61f * core, .5f * pi);
        }
        float f = tip - .064f;
        V star = channel(f);
        float light = pulse(f, -.03f, .13f, .83f, 1.04f);
        glint(star, 8.4f, side < 0 ? opal : pale, 1.21f * light, .5f * pi);
        for (int i = 0; i < 43; i++)
        {
            int k = 3 + int(rnd(i, seed + 9) * 56);
            float age = tip - k / 64.f;
            float e = pulse(age, .02f, .19f, .33f, .68f);
            V p = leader(k) + V{side * (1.2f + 11 * age * rnd(i, seed)), 17 * age};
            dust(p, {.3f * side, 2.3f}, .21f + .53f * rnd(i, seed + 7), i % 3 ? colour : sun, 1.4f * e);
        }
    }
}

// An eye of light held along the monitor seam. The long axis is rotated
// by the player. Glints follow the flow across the join in either direction.
void Paint::gateway()
{
    float h = pulse(t, 0, .19f, .54f, .92f);
    float opening = out(t / .31f), close = smooth(.43f, .97f, t);
    float r = 9 + 54 * opening - 46 * close;
    float gap = 2 + 14 * opening - 13 * close;
    float pass = bell(t, .42f, .138f);
    fade = smooth(0, .075f, t) * smooth(1, .75f, t);
    for (int side : {-1, 1})
    {
        C edge = side < 0 ? lavender : ice;
        for (int j = 0; j < 3; j++)
        {
            auto path = [&](float s) {
                float a = pi * (s - .5f);
                float x = side * (gap + 3 * j + cosf(13 * s + 7 * t + j) * 2.44f);
                return V{cosf(a) * (x + 2.2f * sinf(7 * s + 8 * t + j)), (r + 3 * j) * sinf(a)};
            };
            silk(path, 141, 14, 6 + j * 3, violet, j == 1 ? sun : edge, h * (j == 0 ? .67f : .37f), 7 * t,
                 j + 6 * side, j < 2);
            if (!j)
                glint(path(.2f + .6f * smooth(.12f, .78f, t)), 3.4f, pale, .86f * h, -.26f);
        }
        for (int i = 0; i < 48; i++)
        {
            float u = mod1(t * .54f + rnd(i, side)), a = pi * (u - .5f);
            float z = sq(rnd(i)), heat = sinf(pi * u) * h;
            V p{side * (gap + 3 + 24 * z) * cosf(a), (r + 10 * z) * sinf(a)};
            V v{-side * gap * sinf(a) * .045f, r * cosf(a) * .047f};
            dust(p, v, .22f + .41f * rnd(i, 12), i % 5 ? edge : sun, (.23f + 1.47f * rnd(i, 5)) * heat);
        }
    }
    for (int j = 0; j < 9; j++)
    {
        float z = sat((t - .11f - .23f * rnd(j, 3)) / .47f);
        float heat = (.47f + .79f * rnd(j, 9)) * pulse(z, 0, .21f, .56f, .99f);
        if (heat < .003f)
            continue;
        float y = sym(j) * 38;
        auto path = [&](float s) {
            float x = -51 + 118 * z - (1 - s) * 34;
            return V{x, y * (1 - .78f * bell(x, 0, 22)) + 3.4f * sinf(s * pi + 7 * t + j) * (1 - s)};
        };
        silk(path, 69, 5, 3.2f, violet, j % 3 == 0 ? sun : ice, .61f * heat, 12 * t, 12 + j);
        firefly(path(1), .76f, ice, 1.62f * heat);
    }
    glint({0, -r}, 5.7f, pale, h * .97f, .13f);
    glint({0, r}, 5.7f, pale, h * .97f, .13f);
    burst({}, 10 + 9 * pass, ice, .48f * pass, -.13f);
}

// A pin of ice carried above the pointer, on a fine gold orbit.
void Paint::mote()
{
    fade = smooth(0, .085f, t) * smooth(1, .58f, t);
    float beat = .5f + .5f * sinf(3 * tau * t);
    V p = {14.f + .7f * sinf(2 * tau * t), -14.f + .82f * cosf(2 * tau * t)};
    for (int j = 0; j < 2; j++)
    {
        auto path = [&](float s) {
            float a = 1.75f * t * tau + pi * j + 4.6f * s;
            return p + polar(3 + .63f * sinf(3 * s + 11 * t + j) + 2.98f * (1 - s), a);
        };
        silk(path, 60, 6, 1.72f, violet, j ? lavender : ice, .61f, 12 * t, j + 2);
        firefly(path(1), .48f, j ? sun : ice, 1.2f);
    }
    for (int j = 0; j < 16; j++)
    {
        float u = mod1(rnd(j, 11) + t * 1.7f);
        V pt = p + polar(5 + 5 * u, tau * rnd(j) + u * 1.9f);
        firefly(pt, .23f + .21f * rnd(j, 4), j % 4 ? ice : gold, sq(sinf(pi * u)) * .97f);
    }
    glint(p, 3.9f + .72f * beat, ice, 1.12f + .33f * beat, -.4f);
}

using Byte = uint8_t;
using Bytes = vector<Byte>;

// Six related brush strokes. A spark splits away from the sword tip, then
// travels along a tapered thread. The click target stays open at the centre.
void Paint::wisp(int k)
{
    struct Stroke
    {
        float heading, bend, length, spread, iceTint;
    };

    static constexpr Stroke style[] = {
        {-2.45f, 1.00f, 26, .44f, .12f},   // Quill
        {-1.19f, -1.15f, 25, -.68f, .42f}, // Plume
        {-2.88f, .38f, 27, .94f, .26f},    // Wing
        {-.58f, .91f, 26, -.47f, .20f},    // Flick
        {-2.07f, -.52f, 27, .57f, .48f},   // Shard
        {2.93f, -1.10f, 24, .76f, .31f}    // Whisper
    };
    const Stroke pen = style[k];
    const C moon = mix(lavender, ice, pen.iceTint);
    fade = pulse(t, 0, .22f, .41f, 1);
    // Press has a cool core and a very short ivory glint. Only the tips are hot.
    float ping = bell(t, .18f, .142f);
    burst({}, 9.8f, moon, ping * .81f, -.26f);
    glint({}, 5.4f, pale, .57f * ping, -1.83f);
    for (int j = 0; j < 3; j++)
    {
        float u = sat(t - .042f * j), f = out(u);
        float dir = pen.heading + (j == 0 ? 0 : j == 1 ? pen.spread : 2.62f - .38f * pen.spread);
        float length = pen.length * (j == 0 ? 1.f : j == 1 ? .78f : .59f);
        float bend = pen.bend * (j == 1 ? -.70f : j == 2 ? .46f : 1.f);
        C hue = j == 0 ? moon : j == 1 ? lavender : mix(violet, ice, .18f);
        auto point = [&](float z) {
            float h = (.58f + .42f * z) * smooth(.045f, .91f, u) + (1 - smooth(.045f, .91f, u)) * z;
            float x = (2.4f + length * f) * (.15f + .85f * h);
            float y = bend * sinf(pi * h) * f * (3.8f + .75f * sinf(5 * h + 5 * t)) +
                      .90f * sq(u) * sinf(6 * h + k);
            return V{x, y}.rot(dir) + V{0, -3.7f * u * u};
        };
        float light = (j ? .63f : 1.f) * smooth(.016f, .26f, u) * smooth(.96f, .38f, u);
        silk(point, 32, 6, 2.4f, violet, hue, .44f * light, 5 * t, k * 4 + j, false);
        for (int m = 0; m < 18; m++)
        {
            float z = (m + .5f) / 18, a = light * sinf(pi * z);
            V p = point(float(m) / 18), q = point(float(m + 1) / 18);
            ray(p, q, 1.22f, violet, .28f * a);
            ray(p, q, .44f, hue, 1.08f * a);
            ray(p, q, .19f, opal, .85f * a);
        }
        glint(point(1), j == 0 ? 3.9f : 2.45f, j == 1 ? pale : hue, (j ? .53f : .83f) * light, dir + .17f);
    }
    // The small warm flecks separate in depth. Seeds stay fixed between frames.
    for (int i = 0; i < 25; i++)
    {
        int seed = 31 * k + i;
        float u = sat((t - .16f * rnd(seed, 14)) / .84f);
        float q = out(u), dir = pen.heading + sym(seed, 42) * 1.22f + (i % 4 == 0 ? pi : 0.f);
        float r = (5.5f + 20 * rnd(seed, 4)) * q;
        V p = polar(r, dir) + V{sym(seed, 2) * 2 * q, -5.6f * sq(u)};
        float strength = pulse(u, 0, .23f, .48f, 1) * (.42f + .75f * rnd(seed, 6));
        dust(p, polar((1 - q) * 4.5f + .5f, dir), .27f + .41f * rnd(seed),
             i % 6 == 0 ? sun
             : i % 3    ? moon
                        : lavender,
             strength);
    }
}

struct Spec
{
    int w, h, n;
    const char *name;
};

// Logical width/height and number of frames including the transparent ends.
const Spec specs[] = {
    {164, 164, 41, "Gather"}, {168, 168, 43, "Scatter"}, {132, 132, 46, "Rewind"}, {148, 148, 49, "Seal"},
    {64, 176, 47, "Lightning"},  {168, 184, 47, "Gate"},    {64, 64, 122, "Ember"},   {80, 80, 30, "Quill"},
    {80, 80, 30, "Plume"},    {80, 80, 30, "Wing"},      {80, 80, 30, "Flick"},    {80, 80, 30, "Shard"},
    {80, 80, 30, "Whisper"},
};

Byte packChannel(float v)
{
    return Byte(clamp(int(v * 255 + .5f), 0, 255));
}

Bytes resolve(Paint &a, float dpi)
{
    int w = a.w, h = a.h;
    auto narrow = a.ink.half();
    narrow.blur();
    auto fringe = narrow.half();
    fringe.blur();
    auto wide = fringe.half();
    wide.blur();
    auto halo = wide.half();
    halo.blur();
    halo.blur();
    // The two narrow scroll channels need a shorter penumbra. A broad
    // shadow reaches the edge of the tile and reads as a box on white.
    const bool paired = a.innerGap > 0;
    int outW = roundf(w * dpi / a.dpi), outH = roundf(h * dpi / a.dpi);
    Bytes out(outW * outH * 4);
    for (int y = 0; y < outH; y++)
        for (int x = 0; x < outW; x++)
        {
            float px = (x + .5f) * w / outW, py = (y + .5f) * h / outH;
            C sharp = a.ink.bilinear(px - .5f, py - .5f);
            C l1 = narrow.bilinear(px / 2 - .5f, py / 2 - .5f);
            C l2 = fringe.bilinear(px / 4 - .5f, py / 4 - .5f);
            C l3 = wide.bilinear(px / 8 - .5f, py / 8 - .5f);
            C l4 = halo.bilinear(px / 16 - .5f, py / 16 - .5f);
            C light = paired ? sharp * 1.14f + l1 * .32f + l2 * .22f + l3 * .103f + l4 * .043f
                             : sharp * .86f + l1 * .41f + l2 * .28f + l3 * .29f + l4 * .31f;
            float peak = max({light.r, light.g, light.b});
            if (peak < .001f)
                continue;
            // Luminous core, chromatic fringe and cool penumbra, even on white.
            float b = paired ? max(l1.b, l1.r) * .29f + max(l2.b, l2.r) * .22f + max(l3.b, l3.r) * .13f
                             : max(l2.b, l2.r) * .47f + max(l3.b, l3.r) * .38f + max(l4.b, l4.r) * .15f;
            float shade = .62f * (1 - expf(-b * 2.5f));
            float margin = 2 * min(min(px, w - px) / w, min(py, h - py) / h);
            float edge = smooth(0, paired ? .218f : .12f, margin);
            float fade = edge * a.fade;
            // Leave negative space for the pointer, including the blurred fringe.
            if (paired)
                fade *= smooth(.008f, .058f, peak) *
                        smooth(a.innerGap, a.innerGap + 5.8f, fabsf(px - .5f * w) / a.dpi);
            float alpha = 1 - expf(-peak * 1.66f);
            C haloTint = mix(C{.048f, .017f, .12f}, C{.185f, .036f, .018f}, sat((light.r - light.b) / peak));
            C tonemap{1 - expf(-1.23f * light.r), 1 - expf(-1.23f * light.g), 1 - expf(-1.23f * light.b)};
            C colour = tonemap + haloTint * (shade * (1 - alpha));
            alpha += shade * (1 - alpha);
            int i = (y * outW + x) * 4;
            out[i] = packChannel(colour.b * fade);
            out[i + 1] = packChannel(colour.g * fade);
            out[i + 2] = packChannel(colour.r * fade);
            out[i + 3] = packChannel(alpha * fade);
        }
    return out;
}

Bytes frame(int k, float t, float density)
{
    auto s = specs[k];
    Paint a(s.w * 2, s.h * 2, 2, t);
    a.scene(k);
    return resolve(a, density);
}

void sheet(int count, float density, const string &name, const vector<float> &times, bool light)
{
    int cell = roundf(384 * density), w = cell * times.size(), h = cell * count;
    Bytes pixels(w * h * 3);
#pragma omp parallel for schedule(dynamic)
    for (int i = 0; i < count * (int)times.size(); i++)
    {
        int k = i / times.size(), j = i % times.size();
        auto s = specs[k];
        int sw = roundf(s.w * density), sh = roundf(s.h * density);
        Bytes pic = frame(k, times[j], density);
        for (int y = 0; y < cell; y++)
            for (int x = 0; x < cell; x++)
            {
                int u = x - (cell - sw) / 2, v = y - (cell - sh) / 2;
                int m = 3 * ((y + k * cell) * w + x + cell * j);
                bool inside = u >= 0 && v >= 0 && u < sw && v < sh;
                int n = 4 * (v * sw + u);
                for (int c = 0; c < 3; c++)
                {
                    int bg = light ? 248 : (c == 2 ? 23 : c == 1 ? 10 : 12);
                    pixels[m + c] =
                        inside ? min(255, pic[n + 2 - c] + ((255 - pic[n + 3]) * bg + 127) / 255) : bg;
                }
            }
    }
    FILE *f = fopen(name.c_str(), "wb");
    fprintf(f, "P6\n%d %d\n255\n", w, h);
    fwrite(pixels.data(), 1, pixels.size(), f);
    fclose(f);
}

// Build a perceptual 16-bit palette per effect. Keep transparent glass at
// the finest precision. The texture on disk stores a row's active interval
// plus its indices, so decoding is a bounded gather with no heap allocations.
struct Palette
{
    vector<uint32_t> colours;
    unordered_map<uint32_t, uint32_t> remap;
    int step = 1;

    static uint32_t reduce(uint32_t colour, int step)
    {
        int alpha = colour >> 24;
        if (alpha < 2)
            return 0;
        int d = alpha < 16 ? 1 : alpha < 43 ? max(1, step / 2) : step;
        uint32_t result = 0;
        for (int k = 0; k < 32; k += 8)
        {
            int v = (colour >> k) & 255;
            result |= uint32_t(min(255, d * ((v + d / 2) / d))) << k;
        }
        return result;
    }

    void fit(const vector<Bytes> &shots)
    {
        for (int d = 1; d <= 16; d++)
        {
            step = d;
            remap.clear();
            colours.clear();
            colours.push_back(0);
            remap[0] = 0;
            for (auto &raw : shots)
            {
                if (colours.size() > 65536)
                    break;
                for (size_t i = 0; i < raw.size(); i += 4)
                {
                    uint32_t v;
                    memcpy(&v, &raw[i], 4);
                    v = reduce(v, d);
                    if (remap.emplace(v, colours.size()).second)
                        colours.push_back(v);
                    if (colours.size() > 65536)
                        break;
                }
            }
            if (colours.size() <= 65536)
                return;
        }
        throw runtime_error("palette overflow");
    }
};

struct Tile
{
    int left = 0, top = 0, w = 0, h = 0;
    Bytes data;
    int error = 0;
    double sumSq = 0;
};

Tile encode(const Bytes &pixels, int w, int h, const Palette &palette)
{
    int l = w, t = h, r = 0, b = 0;
    for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            if (pixels[4 * (w * y + x) + 3] < 2)
                continue;
            l = min(x, l);
            t = min(y, t);
            r = max(r, x + 1);
            b = max(b, y + 1);
        }
    if (l >= r || t >= b)
        return {};
    l = max(0, l - 2);
    t = max(0, t - 2);
    r = min(w, r + 2);
    b = min(h, b + 2);
    Tile tile{l, t, r - l, b - t, {}};
    auto put = [&](int v) {
        tile.data.push_back(v & 255);
        tile.data.push_back(v >> 8);
    };
    for (int y = t; y < b; y++)
    {
        int lo = l, hi = r;
        while (lo < hi && pixels[(y * w + lo) * 4 + 3] < 2)
            lo++;
        while (hi > lo && pixels[(y * w + hi - 1) * 4 + 3] < 2)
            hi--;
        put(lo - l);
        put(hi - lo);
        for (int x = lo; x < hi; x++)
        {
            uint32_t v;
            memcpy(&v, &pixels[4 * (w * y + x)], 4);
            uint32_t colour = Palette::reduce(v, palette.step);
            for (int j = 0; j < 32; j += 8)
            {
                int delta = abs(int((v >> j) & 255) - int((colour >> j) & 255));
                tile.error = max(tile.error, delta);
                tile.sumSq += delta * delta;
            }
            put(palette.remap.at(colour));
        }
    }
    return tile;
}

void pack()
{
    FILE *file = fopen("lumen.wfx", "wb");
    if (!file)
        throw runtime_error("bundle path");
    auto put = [&](int32_t v) {
        if (fwrite(&v, 4, 1, file) != 1)
            throw runtime_error("bundle write");
    };
    put(0x32584657);
    put(int(size(specs)));
    for (int k = 0; k < int(size(specs)); k++)
    {
        auto s = specs[k];
        int w = s.w * 3 / 2, h = s.h * 3 / 2;
        put(w);
        put(h);
        put(s.n);
        vector<Tile> tiles(s.n);
        vector<Bytes> shots(s.n);
#pragma omp parallel for schedule(dynamic)
        for (int i = 0; i < s.n; i++)
        {
            float u = float(i) / (s.n - 1);
            shots[i] = frame(k, u, 1.5f);
        }
        Palette palette;
        palette.fit(shots);
        put(palette.colours.size());
        for (uint32_t value : palette.colours)
            put(value);
#pragma omp parallel for schedule(dynamic)
        for (int i = 0; i < s.n; i++)
            tiles[i] = encode(shots[i], w, h, palette);
        long total = 0, decoded = 0;
        double sumSq = 0;
        int err = 0;
        for (auto &tile : tiles)
        {
            put(tile.left);
            put(tile.top);
            put(tile.w);
            put(tile.h);
            put(tile.data.size());
            if (tile.data.size() && fwrite(tile.data.data(), 1, tile.data.size(), file) != tile.data.size())
                throw runtime_error("bundle tile");
            total += tile.data.size();
            decoded += tile.w * tile.h * 4;
            sumSq += tile.sumSq;
            err = max(err, tile.error);
        }
        printf("%-9s  %3d frames  %4d x %4d  %8ld bytes  %5d colours   quantum=%d  max=%d  rms=%.3f\n",
               s.name, s.n, w, h, total, (int)palette.colours.size(), palette.step, err,
               sqrt(sumSq / decoded));
        fflush(stdout);
    }
    if (fclose(file))
        throw runtime_error("bundle flush");
}

int main(int argc, char **args)
{
    prepare();
    if (argc > 1 && string(args[1]) == "sheets")
    {
        sheet(size(specs), 1, "draft.ppm", {.13f, .32f, .49f, .68f}, false);
        sheet(size(specs), 1, "paper.ppm", {.23f, .38f, .54f, .74f}, true);
    }
    else
        pack();
}
