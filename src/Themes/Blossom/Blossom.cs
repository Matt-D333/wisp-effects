// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;

namespace WispDesktop
{
    internal static partial class Blossom
    {
        const int Bark = 0x59303E, Twig = 0xBF7961, Sage = 0x77B486, Mint = 0xE5F8B1;
        const int Berry = 0xA12A56, Rose = 0xF37496, Petal = 0xFFB7CC, Pearl = 0xFFF1E8, Pollen = 0xFFCD63;
        const int Copper = 0xAC512D, Fern = 0x376856;
        const double Tau = 2 * Math.PI, Pitch = 108;

        static double Ease(double x)
        {
            return EdgeCanvas.Smooth(x);
        }

        static double Seed(int key)
        {
            return EdgeCanvas.Seed(key);
        }

        // Three small, hand-graded watercolour ramps. The shadow starts
        // against the calyx, then opens into a pale, sunlit lip.
        static int[] Wash(int shadow, int body, int light, int rim)
        {
            var result = new int[256];
            int[] tones = { shadow, body, light, rim };
            for (int i = 0; i < 256; i++)
            {
                int section = Math.Min(2, i / 85);
                double f = (i - section * 85) / 85.0;
                for (int channel = 0; channel <= 16; channel += 8)
                {
                    int a = (tones[section] >> channel) & 255, b = (tones[section + 1] >> channel) & 255;
                    result[i] |= (int)(a + (b - a) * f + .5) << channel;
                }
            }
            return result;
        }

        static readonly int[] Blush = Wash(0x8A234E, 0xE05583, 0xFFACC5, 0xFFF6ED);
        static readonly int[] Apricot = Wash(0xAC334D, 0xF3777C, 0xFFCCC5, 0xFFF9DF);
        static readonly int[] Magnolia = Wash(0x8B295F, 0xDF6FA5, 0xFFD3DD, 0xFFFAEF);
        static readonly int[] Leaf = Wash(0x243B40, 0x426F57, 0x8FB474, 0xE1E9AB);

        // Project each petal onto its own midrib. Across the midrib, one
        // lobe catches a moving patch of light and the other curls under.
        // Work in the narrow strip's own coordinates, including at 150% DPI.
        static void Blade(EdgeCanvas c, double x, double y, double angle, double length, double width,
                          double bend, double gleam, int[] wash, double a)
        {
            if (a < .012 || length < .36 || width < .09)
                return;
            bool leaf = wash == Leaf;
            double sn = Math.Sin(angle), cs = Math.Cos(angle);
            double x0 = x * c.Scale - .5, y0 = y * c.Scale - .5;
            double l = length * c.Scale, w = width * c.Scale;
            double x1 = x0 + cs * l, y1 = y0 + sn * l;
            double pad = w * (1.23 + Math.Abs(bend)) + .7;
            int left = Math.Max(0, (int)(Math.Min(x0, x1) - pad)),
                right = Math.Min(c.Last, (int)(Math.Max(x0, x1) + pad));
            if (right < c.First || right < left)
                return;
            int first = Math.Max(left, c.First);
            int top = Math.Max(0, (int)(Math.Min(y0, y1) - pad)),
                bottom = Math.Min(c.Height - 1, (int)(Math.Max(y0, y1) + pad));
            double inv = 1 / l, perp = 1 / w, tone = leaf ? 13 : 23;
            double bias = .37 + gleam * .17;
            for (int row = top; row <= bottom; row++)
            {
                int k = c.Origin + first * c.Along + row * c.Inward;
                double d = (left - x0) * cs + (row - y0) * sn;
                double cross = (row - y0) * cs - (left - x0) * sn;
                // Follow the same subpixel steps on both sides of a split petal.
                for (int i = left; i < first; i++)
                {
                    d += cs;
                    cross -= sn;
                }
                for (int i = first; i <= right; i++, k += c.Along, d += cs, cross -= sn)
                {
                    if (d < -.48 || d > l + .48)
                        continue;
                    double t = EdgeCanvas.Unit(d * inv);
                    double hull = 4 * t * (1 - t);
                    double n = cross - w * bend * (t * (2 - t * 1.36));
                    double half = leaf ? w * hull * (1.18 - .49 * t) : w * Math.Sqrt(hull) * (.39 + t * 1.02);
                    if (!leaf)
                        half *= 1 + (n < 0 ? -.076 : .076) + (t - .69) * .12;
                    double rim = half - Math.Abs(n);
                    if (rim < -.5)
                        continue;
                    double v = n * perp;
                    if (!leaf && t > .72)
                    {
                        double split = 1 - EdgeCanvas.Unit(Math.Abs(v + .074) * 4.22);
                        rim = Math.Min(rim, l * (1 - t - (.057 + .064 * gleam) * split));
                    }
                    double cover = EdgeCanvas.Unit(rim + .53);
                    if (cover < .004)
                        continue;
                    double z = v + bend * .39 * t;
                    double light = z - bias;
                    double fold = 1 - EdgeCanvas.Unit(5.7 * light * light);
                    double ridge = EdgeCanvas.Unit(.72 - Math.Abs(n));
                    double shade = leaf ? 45 + 90 * t + 50 * (v > .02 ? 1 : 0) + 54 * ridge + 22 * fold
                                        : 16 + 167 * t + 25 * v + 53 * fold + 19 * gleam - 33 * ridge;
                    // The outer shoulder rolls towards the light. Two
                    // fine veins branch from the calyx on larger petals.
                    if (w > 1.45 && !leaf)
                    {
                        double line = Math.Abs(v + .069 - bend * t * .34);
                        double outer = Math.Abs(line - (t * .93 - .044));
                        double inner = Math.Abs(line - (.56 * t * t + .011));
                        double blade = EdgeCanvas.Unit(1 - Math.Min(outer, inner) * w * 1.91);
                        shade += (51 * blade - 17 * ridge) * EdgeCanvas.Unit(4.2 * (1 - t));
                        shade += 23 * EdgeCanvas.Unit(1 - Math.Abs(v + .57) * 3.14) * t;
                    }
                    if (rim < .93)
                        shade += v < 0 ? -tone : tone;
                    int tint = wash[shade > 255 ? 255 : shade < 0 ? 0 : (int)shade];
                    c.Blend(k, tint, (int)(a * cover * (leaf ? 239 : 248)));
                }
            }
        }

        static void Bud(EdgeCanvas c, double x, double y, double angle, double size, double a)
        {
            double w = size * .37;
            Blade(c, x, y, angle - .28, size * .85, w, .22, .4, Blush, a);
            Blade(c, x, y, angle + .24, size, w, -.26, .9, Magnolia, a * .94);
            c.Dot(x, y, 1.43, Fern, a * .98);
        }

        static void Bloom(EdgeCanvas c, double x, double y, int key, double angle, double radius, double bud,
                          double wind, double phase, double direction, double a)
        {
            if (a < .007)
                return;
            double u = c.Release;
            double gust = Ease((u - .016 - .066 * phase) / .123);
            double turn = Ease((u - .103 - .091 * phase) / .691);
            double open = bud + (1 - bud) * gust;
            double lift = c.Quiet ? .19 : 1;
            double kick = Ease((u - .048 - .096 * phase) / .126) * (1 - Ease((u - .184 - .10 * phase) / .189));
            double pulse = kick * lift * (.26 + .74 * c.Energy);
            double r = radius * (.65 + .35 * open) * (1 + (.17 + .29 * pulse) * gust * (1 - turn));
            double head = a * (1 - Ease((u - .164 - .087 * phase) / .256));
            double fade = a * (1 - Ease((u - .54) / .441));
            double tilt = Seed(key + 57);
            double view = .53 + .47 * tilt;
            double yaw = .68 * Math.Sin(key) + wind;
            double sx = Math.Cos(yaw), sy = Math.Sin(yaw);
            int[] pigment = Pigment(key + 11);
            double shine = .5 + .5 * Math.Sin(c.Phase * .87 + key * .04 + turn * 6);
            if (open < .12)
                Bud(c, x, y, angle, r, head * (1 - Ease(open / .12)));
            double strength = fade * Ease(open / .12);
            if (strength <= .004)
                return;
            double halo = Math.Max(0, c.Depth - y - .5);
            c.Dot(x, y, Math.Min(halo, r * (1.56 + .26 * pulse)), Rose, (.245 + .32 * pulse) * head);
            if (pulse > .014)
            {
                c.Dot(x, y, Math.Min(halo, r * 1.72), Pollen, .29 * pulse * head);
                if (tilt > .56)
                    Dew(c, x, y, r * (1.03 + .47 * pulse), .72 * pulse * head);
            }
            // The foreground petals are shorter in a tilted bloom. Opening,
            // gust and detachment have different delays at every node.
            double travel = lift * (.44 + .56 * c.Energy);
            double inward = Math.Min(travel, Math.Max(0, c.Depth - y - 8) / 96);
            int count = tilt > .76 ? 6 : 5;
            for (int i = 0; i < count; i++)
            {
                int id = key + 213 * i;
                double p = Seed(id + 2), b = Seed(id + 9);
                double radial = (i - (count - 1) * .5) * Tau / count + .28 * (b - .5);
                double baseAngle = angle + radial * open;
                double across = Math.Cos(baseAngle - yaw);
                double along = Math.Sin(baseAngle - yaw) * view;
                double lean = Math.Sqrt(across * across + along * along);
                double petalAngle = Math.Atan2(across * sy + along * sx, across * sx - along * sy);
                double flight = Ease((u - .071 - .107 * phase - .128 * p) / (.52 + .164 * b));
                double distance = travel * flight;
                double sweep = distance * (18 + 67 * b);
                double eddy = flight * 7.9 + p * Tau;
                double drift = Math.Sin(eddy), spring = Math.Sin(flight * Math.PI);
                double dx = direction * (sweep + distance * (19 * drift - 6) + lift * spring * (p - .53) * 25);
                double dy = inward * flight * (27 + 52 * b + 14 * Math.Cos(eddy - .64) + 12 * flight * flight);
                dy += inward * spring * (6 + 8 * p);
                double length = r * (.79 + .29 * b) * (.36 + .64 * lean);
                double shape = 1 + flight * (.17 + .24 * tilt);
                double side = .17 + .83 * Math.Abs(Math.Cos(flight * (4.9 + 5 * b)));
                double width = r * (.374 + .122 * p) * side;
                double roll = petalAngle + flight * (3.8 + 4 * p) * (i % 2 == 0 ? 1 : -1) * lift;
                double face = shine * .51 + .49 * Math.Cos(eddy + petalAngle);
                double px = x + dx, py = y + dy;
                double edge = py + Math.Max(0, Math.Sin(roll) * length * shape) + width * 1.32;
                double opacity = strength * Ease((c.Depth - edge - .5) / 4.6);
                double curl = (b - .42) * .86 + flight * .37 * drift;
                Blade(c, px, py, roll, length * shape, width, curl, face, pigment, opacity);
                // The little double flowers are a second whorl, opening
                // slightly later. Their highlights stay attached to the cup.
                if (i % 2 == 0 && !c.Quiet)
                {
                    double fan = head * Ease((open - .38) / .52) * Ease((radius - 6.4) / 2.8);
                    double tiltIn = petalAngle + .52 * open + .17 * wind;
                    Blade(c, x, y, tiltIn, length * .63, .235 * r, -.74 * curl, .79,
                          i == 0 ? Magnolia : Blush, fan * .93);
                }
                if (p > .76 && flight > .018)
                {
                    double glow = opacity * spring * side;
                    double hop = .68 * length;
                    Mote(c, px + Math.Cos(roll) * hop, py + Math.Sin(roll) * hop, 1.13, glow);
                }
            }
            // A few liberated anthers lead the gust. Preserve the same
            // starting position and give the finer grains the faster path.
            if (turn > 0 && r > 5.4)
            {
                double pollen = fade * Ease(turn / .17) * (1 - Ease((turn - .52) / .46));
                for (int j = 0; j < 2; j++)
                {
                    double s = Seed(key + 11 * j + 75), spin = turn * 8.4 + s * Tau;
                    double xx = x + direction * turn * lift * (35 + 66 * s + 11 * Math.Cos(spin));
                    double yy = y + turn * lift * (31 + 31 * s + 17 * Math.Sin(spin));
                    double lum = pollen * Ease((c.Depth - yy - 1) / 6);
                    double trace = turn * (1 - turn) * .26 * lift;
                    double tx = xx - direction * trace *
                        (35 + 66 * s + 11 * Math.Cos(spin) - 92.4 * turn * Math.Sin(spin));
                    double ty = yy - trace *
                        (31 + 31 * s + 17 * Math.Sin(spin) + 142.8 * turn * Math.Cos(spin));
                    c.Line(tx, ty, xx, yy, .64, Petal, .73 * lum * lift);
                    Mote(c, xx, yy, 1.13 + .45 * s, lum);
                }
            }
            if (head < .012)
                return;
            c.Dot(x, y, .47 * r, Berry, head);
            c.Dot(x, y, .26 * r, Copper, head);
            for (int j = 0; j < (r < 5 ? 3 : 6); j++)
            {
                double theta = angle + Tau * (j * .186 + Seed(key + j) * .062);
                double len = r * (.18 + .26 * Seed(key + j * 21 + 9)) * open * (1 + .85 * pulse);
                double dx = Math.Cos(theta) * len, dy = Math.Sin(theta) * len * view;
                double px = x + dx, py = y + dy;
                c.Line(x, y, px, py, .55, Pearl, .94 * head);
                c.Dot(px, py, .72 + Seed(j + key) * .41, Pollen, 1.73 * head);
                if (pulse > .012)
                {
                    c.Dot(px, py, 2.73, Pollen, .72 * pulse * head);
                    c.Dot(px, py, 1.12, Pearl, pulse * head);
                }
            }
            c.Dot(x, y, 1.21, Pearl, head * 1.12);
        }

        // Bark follows a single gently twisting bough, grown inwards from
        // each corner. The two limbs share a trunk but no repeated segment.
        static double Height(double x, double t)
        {
            double ridge = Math.Sin(x * .027 + t * .19);
            return 7.38 + 2.49 * ridge + 2.1 * Math.Sin(x * .058 - .58 + .46 * ridge) +
                   1.28 * Math.Cos(x * .123 + .69 * ridge);
        }

        static void BarkLine(EdgeCanvas c, double x, double y, double xx, double yy, double weight, double a)
        {
            c.Line(x, y, xx, yy, weight + .86, Bark, a);
            c.Line(x, y + .52, xx, yy + .52, weight * .60 + .19, Twig, a * .91);
            if (weight > .76)
            {
                double shine = .53 + .34 * Math.Cos(x * .139 + .81 * y + .32 * c.Phase);
                c.Line(x, y + .41, xx, yy + .41, .53, Pollen, a * shine * .63);
            }
        }

        struct Stem
        {
            internal double X, Y, Turn, Radius, Ripe, Phase, Visible;
            internal int Key;
        }

        // Reuse the flower heads for one branch run per rendering thread.
        // Painting all the twigs before the petals avoids a twig crossing a
        // flower on the same edge. The buffer contains synthetic artwork only.
        [ThreadStatic]
        static Stem[] heads;

        static int Shoot(EdgeCanvas c, int key, double x0, double origin, double sign, double t,
                         double height, double side, double show, double age, int at)
        {
            double u = c.Release, q = c.Energy;
            double sway = Math.Sin(t * 1.13 + key * .08) * 1.36 + Math.Sin(t * .54 + origin * .014) * 1.72;
            double spring = Ease((u - .01 - .056 * age) / .131) * (1 - Ease((u - .18) / .37));
            double temper = c.Quiet ? .28 : 1;
            double lean = (sway + side * 8.3 * spring + .67 * c.Beat) * temper;
            double reach = 11 + (52 + 39 * Seed(key + 2)) * Ease((q - .054 - .21 * Seed(key + 3)) / .44);
            reach = Math.Min(reach, Math.Max(8, c.Length * .5 - origin + 7));
            double h0 = Height(x0, t);
            double room = Math.Min(1, c.Rim / 62);
            if (origin > 41)
            {
                double baseX = x0 - sign * (3.4 + 6.2 * Seed(key + 3));
                at = Spur(c, key + 31, baseX, Height(baseX, t), -sign, .63 * lean, show, age, at);
            }
            double lastX = x0, lastY = h0;
            double season = Seed(key + 88);
            double delay = Ease((q - .165 - .16 * season) / .33);
            double shoot = Ease((q - .079) / .37);
            double wood = show * (1 - Ease((u - .195) / .384));
            // A short preview may leave only 28 logical pixels for the
            // whole tree. Bend the tallest tips before they reach the cut.
            double leafScale = .32 + .68 * room;
            double ceiling = c.Rim - 16.8 * leafScale;
            double slant = (Seed(key + 73) - .39) * 16;
            int count = Seed(key + 31) > .29 ? 4 : 3;
            for (int j = 1; j <= 15; j++)
            {
                double f = j / 15.0;
                double x = x0 +
                           sign * reach * (f + .056 * Math.Sin(5 * f * season) + .029 * Math.Sin(8 * f)) +
                           lean * f * f;
                double y = h0 + height * f * (1.72 - .87 * f) + slant * Math.Sin(6.65 * f) * f +
                           spring * f * 4.51 * temper + Math.Sin(6.8 * f + season * 3.8) * 5.5 * delay * f;
                y = h0 + (y - h0) * room;
                double rise = y - (ceiling - 8);
                if (rise > 0)
                    y -= rise * rise / (rise + 8);
                if (wood > .005)
                    BarkLine(c, lastX, lastY, x, y, 1.26 - 1.02 * f, wood);
                lastX = x;
                lastY = y;
                if (j != 4 && j != 8 && j != 12 && j != 15)
                    continue;
                int id = key + j * 123;
                double p = Seed(id + 1), r = Seed(id + 5);
                double tilt = (j == 4    ? 1.98
                               : j == 8  ? -.67
                               : j == 12 ? 1.68
                                         : .56) +
                              1.42 * (r - .5) + .063 * lean;
                double angle = sign == 1 ? tilt : Math.PI - tilt;
                double radius = (5.48 + 5.69 * p) *
                                (j == 12   ? .71
                                 : j == 15 ? 1.04
                                           : .96) *
                                (.63 + .41 * shoot) * (.54 + .46 * room);
                double stem = (5.2 + 9.2 * r) * (.38 + .62 * shoot) * (.37 + .63 * room);
                double tipX = x + Math.Cos(angle) * stem + lean * .16 * f;
                double limit = Math.Min(47.6, c.Rim - radius * 1.32 - 3.8);
                double tipY = Math.Min(limit, Math.Max(radius + .8, y + Math.Sin(angle) * stem));
                double midX = (tipX + x) * .5 - sign * 2.1, midY = (tipY + y) * .5 + .8;
                double ready = Ease((q - .07 - .17 * f) / .26);
                if (j == 15)
                    ready = .75 + .25 * ready;
                if (wood > .005)
                {
                    c.Line(x, y, midX, midY, .94, Bark, wood);
                    c.Line(midX, midY, tipX, tipY, .91, Twig, wood);
                    c.Dot(tipX, tipY, 1.57, Fern, wood);
                    double leafAngle = angle + sign * (j == 4 ? -1.74 : 1.33) + lean * .061;
                    double luster = .54 + .44 * Math.Sin(t * .85 + f * 7 + id);
                    double weight = wood * (.66 + .34 * shoot);
                    Blade(c, x, y, leafAngle, (6.7 + 6.3 * p) * leafScale, 1.53 + 1.02 * r, sign * .4,
                          luster, Leaf, weight);
                    if (j == 4 || j == 12)
                    {
                        double ax = x - sign * (6 + 12 * season) * shoot,
                               ay = y + (j == 4 ? -1 : 1) * (3.7 + 2.4 * season) * shoot * room;
                        c.Line(x, y, ax, ay, .88, Sage, weight * shoot);
                        Blade(c, ax, ay, angle - sign * .62, (6.4 + 4 * r) * leafScale, 2.26, -sign * .56,
                              1 - luster, Leaf, weight * shoot);
                        if (j == 4 || r < .42)
                            Bud(c, ax, ay, angle + sign * .69, 3.98 + 2.1 * p, weight * shoot);
                    }
                    if (j != 15 && shoot > .015)
                    {
                        double a = wood * shoot;
                        Blade(c, midX, midY, angle - sign * .92, 5.7 + 2 * r, 1.34, -sign * .4, 1 - luster,
                              Leaf, a * .81);
                        double ax = x + sign * (6.2 + 7 * r), ay = y + (j == 12 ? -1 : 1) * (5.4 + 3 * p) * room;
                        c.Line(x, y, ax, ay, .57, Sage, .91 * a);
                        if (j == 8 || p > .46)
                            Bud(c, ax, ay, sign > 0 ? .8 : 2.35, 3.54 + 1.6 * p, a);
                        else
                            Blade(c, ax, ay, leafAngle + sign * .88, 6.9, 1.8, .21, luster, Leaf, a);
                    }
                }
                if (count == 3 && j == 8)
                {
                    if (wood > .01)
                        Bud(c, tipX, tipY, angle, 4.2, wood);
                    continue;
                }
                if (ready < .01)
                    continue;
                double opening = Ease((q - .198 - .46 * Seed(id + 19) - .085 * f) / .23);
                if (j == 8 && r > .5)
                    opening *= .26;
                heads[at++] =
                    new Stem { X = tipX,        Y = tipY,       Key = id,    Turn = angle + .136 * lean,
                               Radius = radius, Ripe = opening, Phase = age, Visible = ready * show };
            }
            return at;
        }

        // Bend the branch into the side strip. Keep the join still and let
        // the narrow shoot, leaves and buds respond to the breeze.
        const double Junction = 6;
        static void Vine(EdgeCanvas c, double start, int sign, double t, double a)
        {
            double x = start + sign * 24, y = Height(x, t);
            double root = y, wind = Math.Sin(.81 * t + sign * 2 + c.Side);
            for (int i = 1; i <= 16; i++)
            {
                double f = i / 16.0, v = 1 - f;
                double dx = Junction + 18 * v * v * v - 6 * f * v + (2 + wind) * Math.Sin(f * Tau);
                double px = start + sign * dx, py = root + (c.Rim - root) * f * (.31 + .69 * f);
                // On a short display or in Whisper the release has no
                // extra depth. Let the tip part gently from the side strip.
                double part = Ease((c.Release - .038) / .141) * Ease((f - .52) / .35);
                BarkLine(c, x, y, px, py, 1.24 + .19 * wind * v, a * (1 - part));
                if ((i == 9 && c.Rim > 36) || (i == 13 && c.Rim >= 49))
                {
                    double angle = (sign > 0 ? .54 : Math.PI - .54) + .11 * wind;
                    double tipX = px + sign * (i == 9 ? 10 : 7), tipY = py + (i == 9 ? 6 : 4);
                    c.Line(px, py, tipX, tipY, .76, Sage, a);
                    Blade(c, px, py, angle + sign * .58, 9.8, 1.9, .27 * sign, .7, Leaf, a);
                    Blade(c, tipX, tipY, angle - sign, 7.5, 1.76, -.36 * sign, .44, Leaf, a);
                    Bud(c, tipX, tipY, angle, i == 9 ? 6 : 4.3, a);
                }
                x = px;
                y = py;
            }
        }

        // Draw the wood, foliage and flowers of each span together. If
        // stems cross the cut, both workers compute the same curve, but
        // each paints only pixels on its side of the cut.
        internal static void Paint(EdgeCanvas c)
        {
            Action<int, int> draw = (start, stop) => Canopy(c.Clip(start, stop));
            if (c.OnDesktop && c.Energy >= .64 && c.Release == 0 && !c.Quiet &&
                c.Width >= 1800 && Environment.ProcessorCount >= 8)
            {
                int parts = c.Width >= 3000 && Environment.ProcessorCount >= 12 ? 3 : 2;
                EdgeCanvas.Divide(0, c.Width, parts, draw);
            }
            else
                c.Columns(0, c.Width, draw);
        }

        static void Canopy(EdgeCanvas c)
        {
            double q = c.Energy, t = c.Phase * (c.Quiet ? .28 : 1), u = c.Release;
            double level = Ease((q - .06) / .82);
            double length = c.Length * .5;
            double fill = 16 + (length + 28) * Ease((q - .065) / .646);
            double show = c.Show * (c.Side == 2 ? 1 : Ease((q - .13) / .26));
            if (show < .002)
                return;
            double breeze = Math.Sin(t * .88) * .13;
            int perch = -1, visit = Math.Max(0, (int)((c.Length * .276 - 28) / Pitch));
            double side = c.Side >= 2 ? -1 : 1;
            bool vertical = (c.Side & 1) == 1;
            int count = 1 + (int)(length / Pitch), at = 0;
            if (heads == null || heads.Length < count * 12)
                heads = new Stem[count * 12];
            for (int s = 0; s < 2; s++)
            {
                int sign = s == 0 ? 1 : -1;
                double start = s == 0 ? 0 : c.Length;
                double end = show * (1 - Ease((u - .218) / .394));
                double endX = Math.Min(length + 10, fill);
                double join = Ease((q - .38) / .32);
                double lastX = start, lastY = Height(start, t);
                if (vertical)
                    lastY += join * (Junction - lastY);
                else if (end * join > .002)
                    Vine(c, start, sign, t, end * join);
                for (double x = 0; x < endX && end > .002; x += 5)
                {
                    double z = Math.Min(endX, x + 5), px = start + sign * z, py = Height(px, t);
                    double tip = vertical ? 1 - Ease(z / 21) : 0;
                    py += tip * join * (Junction - py);
                    double alpha = end * (1 - tip * (1 - join)) * Ease((endX - z) / 18);
                    double width = 1.89 - (z / (length + 1)) * 1.23 + .38 * Math.Sin(px * .054);
                    BarkLine(c, lastX, lastY, px, py, width, alpha);
                    lastX = px;
                    lastY = py;
                }
                Runner(c, start, endX, t, sign, end * Ease((q - .13) / .57));
                for (int j = 0; j < count; j++)
                {
                    int key = (s * 2907 + j * 1479 + c.Side * 857) * 13;
                    double b = Seed(key), r = Seed(key + 1);
                    double origin = Pitch * j + 4 + (j == 0 ? 10 : 47) * b + (vertical ? 9 : 0);
                    double appear = Ease((fill - origin + 20) / 42) * Ease((length + 5 - origin) / 32);
                    if (appear < .003)
                        continue;
                    double x0 = start + sign * origin;
                    // Allow for the tip of the bough, its longest petal
                    // flight and the one small visitor on the lower edge.
                    double spread = u > 0 ? 335 : 179;
                    if ((x0 + spread) * c.Scale < c.First || (x0 - spread) * c.Scale > c.Last)
                        continue;
                    double height =
                        2 + (13 + 19 * r) * (.43 + .57 * level) * (.27 + .73 * Ease((q - .078) / .42));
                    double age = .69 * origin / length + .31 * b;
                    double inner = Math.Min(Pitch * .79, length - origin - 2);
                    if (inner > 16)
                        Cascade(c, x0 + inner * sign, t, show * appear, key + 92, sign);
                    at = Shoot(c, key, x0, origin, sign, t, height, side, show * appear, age, at);
                    if (s == 1 && j == visit)
                        perch = at - 1;
                }
            }
            Fireflies(c, t, fill, show);
            var stems = heads;
            for (int i = 0; i < at; i++)
            {
                var stem = stems[i];
                double reach = u > 0 ? 149 : 25;
                if ((stem.X + reach) * c.Scale < c.First || (stem.X - reach) * c.Scale > c.Last)
                    continue;
                Bloom(c, stem.X, stem.Y, stem.Key, stem.Turn, stem.Radius, stem.Ripe, breeze,
                      stem.Phase, side, stem.Visible);
            }
            Visitor(c, stems, perch, t, show);
        }
    }
}
