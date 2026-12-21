// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
// Offline spellbook. Reuse the actual indexed animation frames from Wisp.
#include <algorithm>
#include <array>
#include <cmath>
#include <cstdint>
#include <cstdio>
#include <cstring>
#include <stdexcept>
#include <vector>
using namespace std;

int get(FILE *f)
{
    int v;
    if (fread(&v, 4, 1, f) != 1)
        throw "end of pack";
    return v;
}

int half(FILE *f)
{
    int a = fgetc(f), b = fgetc(f);
    return a + 256 * b;
}

using U = uint32_t;
int side = 672;
vector<U> backdrop(side *side), image;

struct Shot
{
    int x, y, w, h;
    vector<U> px;
};

struct Film
{
    int w, h;
    vector<Shot> frames;

    void load(FILE *f)
    {
        w = get(f);
        h = get(f);
        frames.resize(get(f));
        vector<U> palette(get(f));
        for (auto &c : palette)
            c = get(f);
        for (auto &shot : frames)
        {
            int m = get(f), n = get(f);
            shot.x = m - w / 2;
            shot.y = n - h / 2;
            shot.w = get(f);
            shot.h = get(f);
            int bytes = get(f);
            long end = ftell(f) + bytes;
            shot.px.resize(shot.w * shot.h);
            for (int j = 0; j < shot.h; j++)
            {
                int l = half(f), len = half(f);
                for (int i = 0; i < len; i++)
                    shot.px.at(j * shot.w + l + i) = palette.at(half(f));
            }
            if (ftell(f) != end)
                throw "invalid frame";
        }
    }

    void draw(float t, float x = 0, float y = 0, bool reverse = false)
    {
        if (t < 0 || t > 1)
            return;
        const auto &s = frames.at(lround(t * (frames.size() - 1)));
        for (int j = 0; j < s.h; j++)
            for (int i = 0; i < s.w; i++)
            {
                int a = i + s.x, b = j + s.y;
                int cx = side / 2 + lround(x) + a, cy = side / 2 + lround(y) + (reverse ? -b - 1 : b);
                if (cx < 0 || cy < 0 || cx >= side || cy >= side)
                    continue;
                U p = s.px[j * s.w + i];
                if (!p)
                    continue;
                U &dst = image[cy * side + cx];
                int fade = 255 - (p >> 24);
                U out = 0;
                for (int k = 0; k < 24; k += 8)
                    out |= min(255U, ((p >> k) & 255) + (((dst >> k) & 255) * fade + 127) / 255) << k;
                dst = out | 0xff000000;
            }
    }
};

int main(int argc, char **argv)
{
    FILE *f = fopen("lumen.wfx", "rb");
    if (!f || get(f) != 0x32584657 || get(f) != 13)
        return 2;
    array<Film, 7> films;
    for (auto &s : films)
        s.load(f);
    fclose(f);
    for (int y = 0; y < side; y++)
        for (int x = 0; x < side; x++)
        {
            float i = x - side / 2, j = y - side / 2;
            float d = sqrtf(i * i + j * j) / side;
            float light = expf(-d * d * 16);
            backdrop[y * side + x] =
                0xff000000 | (int(10 + light * 7) << 16) | (int(9 + light * 5) << 8) | int(21 + light * 19);
        }
    float duration[] = {2.42f, 1.38f, 1.55f, 1.35f, 1.48f, 1.36f};
    float peak[] = {.19f, .34f, .44f, .31f, .241f, .44f};
    float period[] = {.66f, .70f, .75f, .80f, .55f, .76f, 2.02f};
    if (argc != 2 || strlen(argv[1]) != 1 || !strchr("01245", argv[1][0]))
        return 1;
    int k = argv[1][0] - '0';
    int N = lround(duration[k] * 60);
    for (int n = 0; n < N; n++)
    {
        image = backdrop;
        float t = n / 60.f;
        if (k == 0)
        {
            films[0].draw(t / period[0], -93);
            if (t > .48f && t < 1.21f)
            {
                float q = (t - .48f) / .73f;
                q = q * q * (3 - 2 * q);
                films[6].draw((t - .48f) / period[6], -116.f + 186.f * q, 23.5f - 45 * sinf(q * 3.14159f));
            }
            films[1].draw((t - 1.21f) / period[1], 93);
        }
        else if (k == 4)
        {
            films[4].draw(t / period[4]);
            films[4].draw((t - .76f) / period[4], 0, 0, true);
        }
        else
        {
            int film = k == 5 ? 5 : k + 1;
            films[film].draw(t / period[film]);
        }
        if (n == lround(peak[k] * 60))
        {
            char path[32];
            sprintf(path, "still%d.bgra", k);
            FILE *poster = fopen(path, "wb");
            if (!poster || fwrite(image.data(), 4, image.size(), poster) != image.size() || fclose(poster))
                return 4;
        }
        if (fwrite(image.data(), 4, image.size(), stdout) != image.size())
            return 3;
    }
    return 0;
}
