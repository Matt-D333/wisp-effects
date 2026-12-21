// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
#include <algorithm>
#include <array>
#include <cmath>
#include <cstdint>
#include <cstdio>
#include <string>
#include <vector>
using namespace std;

int get(FILE *f)
{
    int x = 0;
    if (fread(&x, 4, 1, f) != 1)
        throw "file error";
    return x;
}

int word(FILE *f)
{
    int a = fgetc(f), b = fgetc(f);
    if (b < 0)
        throw "short";
    return a + 256 * b;
}

int main()
{
    FILE *f = fopen("lumen.wfx", "rb");
    if (!f || get(f) != 0x32584657 || get(f) != 13)
        return 1;
    const char *titles[] = {"Gather", "Scatter", "Chrono", "Seal",  "Bolt",  "Gate",   "Ember",
                            "Quill",  "Plume",   "Wing",   "Flick", "Shard", "Whisper"};
    int errors = 0;
    for (auto title : titles)
    {
        int w = get(f), h = get(f), n = get(f), q = get(f);
        vector<int> palette(q);
        for (auto &c : palette)
            c = get(f);
        vector<unsigned char> a(w * h), old(w * h);
        vector<int> density(n);
        int peak = 0, edge = 0, jump = 0, jumpframe = 0, motion = 0, mframe = 0, gaps = 0, zeroes = 0;
        for (int k = 0; k < n; k++)
        {
            int x = get(f), y = get(f), width = get(f), height = get(f), bytes = get(f);
            if ((w < x + width) || (h < y + height))
                return 2;
            long end = ftell(f) + bytes;
            fill(a.begin(), a.end(), 0);
            int energy = 0, manhattan = 0;
            for (int j = 0; j < height; j++)
            {
                int l = word(f), len = word(f);
                if (l + len > width)
                    return 3;
                for (int i = 0; i < len; i++)
                {
                    unsigned c = palette.at(word(f));
                    int alpha = c >> 24;
                    if (alpha < int(c & 255) || alpha < int((c >> 8) & 255) || alpha < int((c >> 16) & 255))
                        errors++;
                    int u = x + l + i, v = y + j;
                    if (u <= 0 || v <= 0 || u >= w - 1 || v >= h - 1)
                        edge = max(edge, alpha);
                    a[v * w + u] = alpha;

                    energy += alpha;
                }
            }
            if (ftell(f) != end)
                return 4;
            if (energy == 0)
                zeroes++;
            if (k == 0 || k == n - 1)
            {
                if (energy > 0)
                    errors++;
            }
            density[k] = energy;
            if (k > 0 && abs(energy - density[k - 1]) > jump)
            {
                jump = abs(energy - density[k - 1]);
                jumpframe = k;
            }
            if (energy > peak)
            {
                peak = energy;
            }
            for (int i = 0; i < w * h; i++)
                manhattan += abs(a[i] - old[i]);
            if (manhattan > motion)
            {
                motion = manhattan;
                mframe = k;
            }
            if (k > n * .07 && k < n * .88 && energy == 0)
                gaps++;
            swap(a, old);
        }
        printf("%-8s %3d frames, %2d blank, edge %d, gaps %d, largest energy step %.2f at %d, largest pixel "
               "motion %.2f at %d \n",
               title, n, zeroes, edge, gaps, float(jump) / peak, jumpframe, float(motion) / peak, mframe);
        string levels = " .-:~=+*#%@";
        for (int i = 0; i < n; i++)
            printf("%c", levels[int(roundf(float(density[i]) / peak * (levels.size() - 1)))]);
        puts("");
        if (gaps || edge > 4 || jump > peak * .24 || peak < 1)
            errors++;
    }
    if (fgetc(f) != EOF)
        return 6;
    fclose(f);
    printf("Failures %d\n", errors);
    return errors ? 1 : 0;
}
