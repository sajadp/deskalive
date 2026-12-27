#pragma once
#include "CursorMotion.hpp"
namespace companion {
// The Windows rig, in logical points. Canvas only supplies vector primitives.
// Project joints once for drawing, the bone inspector and geometry tests.
template <class Canvas> struct PetRig {
    Canvas &g;
    CursorMotion &m;
    PetRig(Canvas &canvas, CursorMotion &motion) : g(canvas), m(motion) {}
    struct V {
        float x, y, z;
        V(float x = 0, float y = 0, float z = 0) : x(x), y(y), z(z) {}
        V operator+(V b) const { return V(x + b.x, y + b.y, z + b.z); }
        V operator-(V b) const { return V(x - b.x, y - b.y, z - b.z); }
        V operator*(float k) const { return V(x * k, y * k, z * k); }
        V &operator+=(V b) { return *this = *this + b; }
    };
    // Integrate local offsets so a head turn does not tear an ear away
    // from its root. Only advance once for any given displayed pose.
    struct Joints {
        struct Joint {
            V p, v;
            float stamp;
        };
        Joint state[32]{};
        V Move(int id, V goal, float now, float speed, float damping) {
            Joint joint = state[id];
            float elapsed = now - joint.stamp;
            if (joint.stamp == 0 || elapsed > .14f || elapsed < 0) {
                joint.p = goal;
                joint.v = V();
            } else if (elapsed > 0) {
                int count = (int)ceil(elapsed * 250);
                float h = elapsed / count;
                for (int i = 0; i < count; i++) {
                    joint.v += ((goal - joint.p) * speed - joint.v * (2 * damping)) * (speed * h);
                    joint.p += joint.v * h;
                }
            }
            joint.stamp = now;
            state[id] = joint;
            return joint.p;
        }
    };
    Joints joints;
    float time;
    static float S(float a) { return (float)sin(a); }
    static float C(float a) { return (float)cos(a); }
    static float Sat(float a) { return bigger(0, smaller(1, a)); }
    static V Mix(V a, V b, float k) { return a + (b - a) * k; }
    static float Blend(float a, float b, float k) { return a + (b - a) * k; }
    float cs, ss, liftOff;
    struct Bone {
        V a, b;
        int paint;
    };
    Bone skeleton[160];
    int boneCount = 0;
    void Link(V a, V b, int paint) {
        if (boneCount < 160)
            skeleton[boneCount++] = {a, b, paint};
    }
    void Overlay() {
        for (int i = 0; i < boneCount; i++) {
            const auto &bone = skeleton[i];
            Begin(bone.a);
            L(bone.b);
            Stroke(bone.paint, .82f);
            Dot(white, bone.a.x, bone.a.y, 1, 1);
            Dot(white, bone.b.x, bone.b.y, 1, 1);
        }
    }
    static constexpr int white = 0xffffff, cream = 0xfff2d6, ink = 0x352234, rose = 0xff9285;
    int kind, fur, trim, line;
    float walk, phase, run, rest, board, sn, co, look, front, ht, span;
    float grip, tuck, attack, wind, weight, dip, air;
    float pitchBill, lie, fall;
    V billVector;
    float WingHit(int side) {
        return (m.Both() || side < 0) ? m.Strike(side) * (1 - tuck) * (1 - board) : 0;
    }
    // Pitch turns the markings and limbs around the body in a head-on roll.
    // A profile roll uses the screen-plane rotation instead.
    float pitch, depthTuck, headDepth;
    V hip, chest, head, point;
    static V P(float x, float y) { return V(x, y, 0); }
    V Body(float x, float y, float z) {
        float depth = z * co - x * sn;
        return V(x * co + z * sn, y + .26f * depth, depth);
    }
    void Dot(int paint, float x, float y, float w, float h) {
        if (w > .01f && h > .01f)
            g.dot(paint, x, y, w, h);
    }
    void Begin(V p) {
        point = p;
        g.begin(p.x, p.y);
    }
    void Begin(float x, float y) { Begin(P(x, y)); }
    void L(V b) {
        g.line(b.x, b.y);
        point = b;
    }
    void L(float x, float y) { L(P(x, y)); }
    void B(V a, V b, V c) {
        g.cubic(a.x, a.y, b.x, b.y, c.x, c.y);
        point = c;
    }
    void B(float x1, float y1, float x2, float y2, float x, float y) { B(P(x1, y1), P(x2, y2), P(x, y)); }
    void Q(V a, V b) { B(Mix(point, a, 2.0f / 3), Mix(b, a, 2.0f / 3), b); }
    void Q(float ax, float ay, float x, float y) { Q(P(ax, ay), P(x, y)); }
    void Stroke(int c, float w = .82f) { g.stroke(c, w); }
    void Fill(int c) { g.fill(c); }
    static V Unit(V p) { return p * (1 / (float)sqrt(.00001f + p.x * p.x + p.y * p.y)); }
    static V Perp(V a) { return P(-a.y, a.x); }
    static V Bezier(V a, V b, V c, V d, float k) {
        V v = Mix(b, c, k);
        return Mix(Mix(Mix(a, b, k), v, k), Mix(v, Mix(c, d, k), k), k);
    }
    // The two edges of the same swept curve form one tapered shape. No dots
    // or individual link contours are visible along a leg, tail or arm.
    V spine[33], edge[33];
    void Ribbon(int count, float baseWidth, float endWidth, int color, float taper = 1) {
        bool folded = false;
        for (int j = 0; j <= count; j++) {
            V tangent = spine[smaller(count, j + 1)] - spine[bigger(0, j - 1)];
            float q = (float)j / count;
            edge[j] = Perp(Unit(tangent)) * Blend(baseWidth, endWidth, Blend(q * q, q, taper));
            if (j > 0 && edge[j].x * edge[j - 1].x + edge[j].y * edge[j - 1].y <
                             .7f * (edge[j].x * edge[j].x + edge[j].y * edge[j].y))
                folded = true;
        }
        // Tight bends can make the two outer contours cross. Only stroke the
        // centerline on those frames, so the silhouette stays connected.
        if (folded) {
            Begin(spine[0]);
            for (int j = 1; j <= count; j++)
                L(spine[j]);
            Stroke(color, endWidth * 1.86f);
        }
        Begin(spine[0] + edge[0]);
        for (int j = 1; j <= count; j++)
            L(spine[j] + edge[j]);
        V axis = Perp(edge[count]) * -1;
        B(spine[count] + edge[count] + axis * 1.25f, spine[count] - edge[count] + axis * 1.25f,
          spine[count] - edge[count]);
        for (int j = count - 1; j >= 0; j--)
            L(spine[j] - edge[j]);
        Fill(color);
    }
    float blink;
    void Eye(float x, float y, float width, float height, float gaze) {
        if (width < .28f)
            return;
        if (blink > .83f || m.Dizzy() > .075f) {
            if (m.Dizzy() > .075f) {
                Begin(x - width * .65f, y - 2);
                L(x + width * .65f, y + 2);
                Stroke(ink, 1.35f);
                Begin(x + width * .65f, y - 2);
                L(x - width * .65f, y + 2);
                Stroke(ink, 1.35f);
            } else {
                Begin(x - width * .9f, y);
                Q(x, y + (m.Joy() > 0 ? -3 : 3), x + width * .9f, y - .4f);
                Stroke(ink, 1.28f);
            }
            return;
        }
        height *= 1 - blink;
        Dot(white, x, y, width, height);
        float iris = width * .76f, px = x + width * .18f * gaze, py = y + height * .09f * m.LookY();
        Dot(ink, px, py, iris, height * .85f);
        Dot(white, px - iris * .28f, py - height * .38f, iris * .26f, height * .19f);
    }
    static V Within(V root, V end, float length) {
        V d = end - root;
        return d.x * d.x + d.y * d.y <= length * length ? end : root + Unit(d) * length;
    }
    V Folded(float x, float down, float forward) {
        float s = S(pitch), c = C(pitch);
        return V(x, 1 + down * c + forward * s, forward * c - down * s);
    }
    float Side() const { return S(m.RollYaw()) < 0 ? -1 : 1; }
    float WeightShift() const { return m.Both() ? 0 : m.Raise(-1) - m.Raise(1); }
    float Work(int side) { return bigger(m.Strike(side) * (1 - tuck), grip); }
    V Reach(int side) {
        // Undo the torso lean before aiming. A small offset leaves the cursor
        // itself unobstructed and separates the two hands during a pull.
        float ax = m.AimX(), ay = m.AimY() + liftOff;
        float sep = 1.5f + 3.3f * bigger(grip, smaller(m.Strike(-1), m.Strike(1)));
        return P(ax * cs + ay * ss + sep * side, ay * cs - ax * ss - 2.7f + side * sn * grip * 2);
    }
    V Key(int side) { return P(side * (10 + 4 * S(m.TypingBeat() * .54f + side)), 12 + 11 * m.Stroke(side)); }
    // During stance translate backwards linearly in body space. The short
    // swing phase recovers along a raised arc, with different timing in a bound.
    static void StepArc(float phase, float run, float amount, float &travel, float &lift) {
        float k = phase / 6.2831853f;
        k -= floorf(k);
        float stance = Blend(.58f, .33f, run), length = Blend(44, 100, run) * stance;
        if (k < stance) {
            travel = (.5f - k / stance) * length * amount;
            lift = 0;
        } else {
            float swing = (k - stance) / (1 - stance), height = S(swing * 3.14159265f);
            travel = (swing * swing * (3 - 2 * swing) - .5f) * length * amount;
            lift = (8.5f + 6 * run) * height * height * amount;
        }
    }

    // Torso, ears and cheeks use different profiles. Rotate in depth by
    // changing the spread of facial landmarks, never by flipping the drawing.
    void Tail() {
        V root = hip + Body(0, 0, -6);
        Link(hip, root, 0xab65ee);
        if (kind == 3 || kind == 6) {
            V puff = root + Body(0, -2, -10);
            Link(root, puff, 0xab65ee);
            float x = puff.x, y = puff.y;
            Begin(x - 6, y + 3);
            B(x - 10, y - 2, x - 6, y - 7, x - 2, y - 6);
            Q(x + 2, y - 10, x + 6, y - 5);
            B(x + 12, y + 5, x - 1, y + 10, x - 6, y + 3);
            Fill(white);
            return;
        }
        bool dog = kind == 1;
        V a = spine[0] = root, free = root;
        float wag = (m.Joy() > 0 ? 22 : 14) * time, lower = rest * .8f + m.Nap() * .18f;
        float raised = Sat(wind * .64f + attack + grip * .37f);
        float flip = m.Both() || m.Paw() < 0 || m.Raise(-1) > 0 ? 1 : -1;
        float length = dog ? .83f : 1, sign = Side();
        for (int j = 1; j <= 24; j++) {
            float k = j / 24.0f,
                  side = Blend(.65f + .35f * S(3 * time - 3 * k), .16f * S(phase - 3 * k), walk);
            if (dog)
                side += .99f * S(wag - 2.8f * k) * (1 - m.Nap());
            float lift = Blend(.17f + (dog ? 1.52f : 1.72f) * k + .21f * S(time * 3 - 3 * k) - .88f * run,
                               .24f * S(time * 3 - 3 * k) - .11f, lower);
            float angle = side + lower * k * 2.7f + m.Steer() * k * .85f + .46f * (m.Tail() - m.Facing());
            angle += co * co * (.8f - .42f * walk) * (1 - lower);
            float rear = Sat(-co) * Sat(-co);
            // Keep the tip outside the spine silhouette when running straight away.
            angle = Blend(angle, .95f + .23f * S(time * 4 - 2 * k) + (dog ? .63f * S(wag - 2 * k) : 0), rear);
            lift = Blend(lift, .25f + 1.22f * k, rear);
            free += Body(S(angle) * C(lift), -S(lift), -C(angle) * C(lift)) * ((dog ? 29 : 45) / 24.0f);
            // Counterbalance the striking paw. Bend from the hips towards the
            // tip, keeping a little trailing motion after the body stops.
            a = free;
            if (raised > 0) {
                V arch = Bezier(root, root + Body(16 * flip, -5, -16) * length,
                                root + Body(29 * flip, -16, -15) * length,
                                root + Body((24 + 4 * S(4 * time - 3 * k)) * flip, -32, -12) * length, k);
                a = Mix(free, arch, raised);
            }
            if (tuck > 0) {
                auto wrapped = depthTuck > 0 ? Folded(18 * S(k * 5), -11 + 24 * k, -12 * C(k * 2.5f))
                                             : Bezier(root, P(-27 * sign, 1), P(-16 * sign, 31),
                                                      P((dog ? 3 : 15) * sign, 14), k);
                a = Mix(a, wrapped, tuck);
            }
            if (lie > 0) a = Mix(a, root + P(fall * (dog ? 24 : 37) * k, -8 * S(k * 2.4f) + k * 5 * m.Kick()), lie);
            spine[j] = a;
            if (j % 3 == 0)
                Link(spine[j - 3], a, 0xab65ee);
        }
        Ribbon(24, dog ? 6 : 3.85f, dog ? 1.35f : 2.4f, fur, 0);
        for (int j = dog ? 16 : 6; j <= 20; j += 5) {
            Begin(spine[j] + edge[j]);
            L(spine[j + 2] + edge[j + 2]);
            L(spine[j + 2] - edge[j + 2]);
            L(spine[j] - edge[j]);
            Fill(dog ? cream : trim);
        }
        if (dog) {
            Begin(spine[17] + edge[17]);
            for (int j = 18; j <= 24; j++)
                L(spine[j] + edge[j]);
            for (int j = 24; j >= 17; j--)
                L(spine[j] - edge[j]);
            Fill(cream);
        }
    }
    void Leg(int side, bool fore, bool far) {
        bool rabbit = kind == 3, sheep = kind == 6;
        float offset = side < 0 ? 3.141593f : 0;
        float gait = phase + (fore ? offset * Blend(1, .24f, run)
                                   : offset * Blend(1, .19f, run) + Blend(2.79f, 3.55f, run));
        if (rabbit)
            gait = phase + (fore ? 1.85f : 0);
        float travel, lift;
        StepArc(gait, run, walk, travel, lift);
        float ground = 25 - 3 * rest - 8 * m.Curl() - 6 * m.Flight() + smaller(ht, 0) * .62f;
        float slap = fore ? Work(side) : 0;
        V start = fore ? chest : hip;
        V anchor = start + Body(side * 7, fore ? 2 : 0, fore ? 2 : 0);
        if (fore)
            anchor += P(.75f * side * slap, 1.2f * slap);
        V pad = Body(side * (8 + (fore ? 0 : 4 * rest)), ground - lift,
                     (fore ? span + 4 : -span + 5 * rest) + travel);
        if (fore)
            pad.y -= (4.5f + 1.8f * rest) * co * co * (1 - walk);
        if (fore) {
            float ready = m.Raise(side) * (1 - grip) * (1 - tuck);
            pad += Body(0, 0, 9 * m.Stretch());
            // The lifted foot clears the cheek and travels in a hooked arc. The
            // opposite foot remains planted through the transfer of weight.
            auto raised = anchor + Body(side * 15, -4, 15) + P(0, -3 * co * co);
            pad = Mix(pad, raised, ready);
            V target = Reach(side);
            // At monitor edges the pointer may be above the animal. Keep both
            // paws below the shoulder even after the final radial limit.
            target.x = anchor.x + bigger(-19, smaller(19, target.x - anchor.x));
            target.y = bigger(target.y, anchor.y + 7);
            pad = Mix(pad, target, slap);
            V loose = anchor + joints.Move(side < 0 ? 21 : 22, pad - anchor, time, 59, .87f);
            pad = Mix(pad, loose, .55f * (1 - slap) * bigger(ready, slap));
            pad = Mix(pad, Key(side), board);
        }
        if (lie > 0) {
            float kick = m.Kick() * (fore ? 4 : -5);
            pad = Mix(pad, anchor + P(side * 3 + (fore ? 1 : -4) * fall, (fore ? 14 : 17) + side * 2 + kick), lie);
        }
        pad = Mix(pad, anchor + P(side * 2 - (fore ? -3 : 3) * sn, fore ? 9 : 7), tuck);
        if (depthTuck > 0) {
            anchor = Mix(anchor, Folded(side * 7, 4, fore ? 6 : -5), depthTuck);
            pad = Mix(pad, Folded(side * (fore ? 8 : 11), 15, fore ? 10 : -9), depthTuck);
        }
        // Solve shoulder/elbow/wrist in projected space, after applying gesture
        // springs. An out-of-range pointer cannot lengthen a forearm.
        float limit = fore ? (rabbit ? 21 : sheep ? 21.5f : 23) : 25;
        pad = Within(anchor, pad, limit);
        V axis = pad - anchor;
        if (axis.x * axis.x + axis.y * axis.y < 9) {
            pad = anchor + P(side, 3);
            axis = pad - anchor;
        }
        V d = Unit(axis), normal = Perp(d);
        V wrist = pad - d * 2.6f;
        V spanVec = wrist - anchor;
        float elbow = (float)sqrt(bigger(0, (limit - 2) * (limit - 2) - spanVec.x * spanVec.x -
                                                spanVec.y * spanVec.y)) *
                      .5f;
        float bend =
            Blend((fore ? 1 : -1) * sn - side * .5f * co * co * (1 - slap) * (1 - walk), -side, board);
        V mid = Mix(anchor, wrist, .5f) + normal * (smaller(6, elbow) * bend);
        Link(start, anchor, 0xe94387);
        Link(anchor, mid, 0x13b7ed);
        Link(mid, wrist, 0xe94387);
        Link(wrist, pad, 0x13b7ed);
        int coat = sheep ? 0x624452 : far ? trim : fur, foot = sheep ? 0x3f293f : rabbit ? white : cream;
        float w = sheep ? 3 : fore ? 4.7f : rabbit ? 7 : 6.4f;
        V base1 = anchor + normal * w, base2 = anchor - normal * w;
        V end1 = pad + normal * 3.65f, end2 = pad - normal * 3.65f;
        V ctl = mid + (mid - Mix(anchor, wrist, .5f)) * .62f;
        Begin(base1);
        Q(ctl + normal * (w + .6f), end1);
        B(end1 + d * 4.7f, end2 + d * 4.7f, end2);
        Q(ctl - normal * w, base2);
        B(base2 - d * w * 1.41f, base1 - d * w * 1.41f, base1);
        Fill(coat);
        if (!far) {
            float inner = side > 0 ? 1 : -1;
            V crease = ctl + normal * (inner * w);
            Begin(Mix(anchor + normal * (inner * w), crease, .64f));
            Q(crease, pad + normal * (inner * 3.65f));
            Stroke(line, .94f);
        }
        // Mitten-shaped paw fused to the wrist. One crease, no joint caps.
        V toe = pad + P(sn * (rabbit ? 3 : 1.9f), 1);
        if (slap > 0 || board > 0)
            toe = Mix(toe, pad + d * 1.25f, bigger(slap, board));
        Begin(end1 - d * .64f);
        Q(pad - d * 3.35f, end2 - d);
        B(toe - normal * 6 + d * 3.75f, toe + normal * 5 + d * 5, end1 - d * .64f);
        Fill(foot);
        if (depthTuck > .65f && pad.z > 4 && !sheep) {
            float r = Sat((pad.z - 4) * .11f);
            Dot(rose, pad.x, pad.y + 1, 1.76f * r, 1.38f * r);
            for (int k = -1; k <= 1; k++)
                Dot(rose, pad.x + k * 1.85f, pad.y - 1.4f + k * k * .6f, .76f * r, .81f * r);
        }
    }
    void Trunk() {
        float x = hip.x, y = hip.y, u = chest.x, v = chest.y;
        float side = magnitude(sn), left = smaller(x, u), right = bigger(x, u);
        V a = x > u ? chest : hip, b = x > u ? hip : chest;
        float h = (12.7f + m.Landing() * 1.2f + m.Curl() * 2);
        Begin(a.x - 13, a.y);
        B(a.x - 13, a.y - h * 1.21f, a.x - 7, a.y - h - 2, a.x + 2, a.y - h);
        B(Blend(left, right, .65f), a.y - h + 2, b.x + 9, b.y - h - 6, b.x + 12, b.y - 5);
        B(b.x + 18, b.y + 11, b.x + 8, b.y + h, b.x, b.y + h);
        B(Blend(left, right, .4f), a.y + h - 2, a.x - 15, a.y + h + 6, a.x - 13, a.y);
        Fill(fur);
        if (kind == 6) {
            float width = (right - left) * .5f + 16, ox = (left + right) * .5f, oy = (y + v) * .5f;
            Begin(ox + width, oy);
            for (int j = 0; j < 12; j++) {
                float q = (j + .5f) * .5235988f;
                Q(ox + (width + 6) * C(q), oy + 20 * S(q), ox + width * C(q + .2617994f),
                  oy + 14 * S(q + .2617994f));
            }
            Fill(fur);
            Begin(ox - 9, oy + 6);
            Q(ox - 4, oy + 11, ox, oy + 6);
            Q(ox + 5, oy + 10, ox + 8, oy + 5);
            Stroke(line);
        } else if (kind == 0) {
            for (int j = -1; j <= 1; j++) {
                float xx = (x + u) * .5f + j * (3 + 3 * side), yy = (y + v) * .5f - 9.4f;
                Begin(xx - 1.6f, yy);
                Q(xx, yy - 2, xx + 1.6f, yy);
                Q(xx + 1, yy + 6, xx + 3 * sn, yy + 8);
                Q(xx - 2, yy + 6, xx - 1.6f, yy);
                Fill(trim);
            }
        }
        if (co > -.05f && kind != 6) {
            float w = 10 * Sat((co - .1f) * 1.3f), xx = u + sn * 5;
            Begin(xx - w, v + 2);
            Q(xx, v - 4, xx + w, v + 2);
            Q(xx + 1, v + 22, xx - w, v + 2);
            Fill(kind == 3 ? white : cream);
        }
        if (kind == 1) {
            Begin(u - 11, v);
            Q(u, v + 6, u + 11, v - 1);
            Stroke(0x288e8b, 3.1f);
            if (co > 0)
                Dot(0xf9bd43, u + sn * 9, v + 5, 2.1f, 2.65f);
        }
    }
    void Ear(int i) {
        bool dog = kind == 1, rabbit = kind == 3, sheep = kind == 6;
        float flick = S(phase - .73f + i * .41f) * walk + .28f * S(3 * time + i) + m.Landing();
        if (i == 1)
            flick += m.Curious() * 1.4f;
        float side = i * (.64f + .36f * magnitude(front));
        V root = P(side * (rabbit ? 7 : 13) - look * 4, -9 + 2.6f * look * i);
        V goal = P(side * (dog      ? 10
                           : rabbit ? 7
                           : sheep  ? 14
                                    : 4) -
                       look * (rabbit ? 18 : 4),
                   dog      ? 17
                   : sheep  ? 4
                   : rabbit ? -25
                            : -13);
        goal += P(i * flick * (rabbit ? 5 : 2) - m.Steer() * (rabbit ? 8 : 2),
                  flick * (dog ? -5 : 2) + m.Nap() * 8 + (rabbit ? 8 * m.Run() * magnitude(look) : 0));
        goal = Mix(goal, P(side * (rabbit ? 9 : 5) - look * 5, dog ? 9 : sheep ? 3 : rabbit ? -7 : -5), tuck);
        if (lie > 0) goal = Mix(goal, P(i * 4 - 3 * fall, dog ? 12 : rabbit ? -18 : -9), lie);
        V tip = root + joints.Move(i < 0 ? 1 : 2, goal, time, rabbit ? 26 : dog ? 23 : 37, .62f);
        V middle = Mix(root, tip, .5f) + P(i * 2, -2);
        Link(head, head + root, 0x21c694);
        Link(head + root, head + middle, 0x21c694);
        Link(head + middle, head + tip, 0x21c694);
        if (dog) {
            Begin(root + P(-i * 5, 1));
            Q(root + P(i * 3, -8), middle + P(i * 4, -5));
            B(tip + P(i * 11, 5), tip + P(-i * 5, 10), tip + P(-i * 6, 1));
            Q(middle + P(-i * 4, 2), root + P(-i * 5, 1));
            Fill(0x773932);
            Begin(middle + P(i * 4, -4));
            Q(tip + P(i * 5, 2), tip + P(i, 3));
            Stroke(0x9b5142);
        } else if (!sheep && !rabbit) {
            Begin(root + P(-i * 8, -2));
            Q(tip + P(-i * 2, -3), tip);
            Q(tip + P(i * 3, 1), root + P(i * 6, 8));
            Fill(fur);
            if (front > 0) {
                Begin(root + P(-i * 3, -3));
                L(tip + P(0, 3.6f));
                Q(tip + P(i * 1.5f, 6), root + P(i * 3, 1));
                Fill(rose);
            }
        } else {
            V n = Perp(Unit(tip - root)) * (sheep ? 5.3f : 6.3f);
            Begin(root + n * .69f);
            B(middle + n, tip + n * 1.22f, tip);
            B(tip - n * 1.28f, middle - n * 1.15f, root - n * .65f);
            Fill(sheep ? 0x493244 : fur);
            if (front > 0) {
                Begin(root + n * .35f);
                Q(middle + n * .5f, Mix(root, tip, .85f));
                Q(middle - n * .8f, root - n * .35f);
                Fill(0xffabb0);
            }
        }
    }

    void MammalHead() {
        bool cat = kind == 0, dog = kind == 1, bunny = kind == 3, sheep = kind == 6;
        g.save();
        g.translate(head.x, head.y);
        ProjectFace();
        g.rotate((12 * m.Curious() + 4 * m.Steer() + 3 * m.Joy() * S(time * 7) - 4 * look * m.Push()) *
                 (1 - lie) - fall * lie * 89);
        float q = .048f * m.Landing() + .052f * wind - .032f * m.Flight();
        g.scale(1 + q, 1 - q);
        for (int i = -1; i <= 1; i += 2)
            if (!dog || i * look > .42f || front < -.25f)
                Ear(i);
        if (cat) {
            Begin(-19, -1);
            Q(-19, -17, 0, -15);
            Q(19, -17, 19, -1);
            L(21, 3);
            L(18, 3);
            L(20, 7);
            B(12, 13, 7, 14, 0, 14);
            Q(-11, 14, -20, 7);
            L(-18, 3);
            L(-21, 3);
            Fill(fur);
            for (int i = -1; i <= 1; i += 2) {
                Begin(i * 18.6f, -.5f);
                L(i * 12, 1);
                L(i * 18, 2);
                Fill(trim);
                Begin(i * 19, 4);
                L(i * 14, 5.3f);
                L(i * 18, 6.4f);
                Fill(trim);
            }
            for (int i = -1; i <= 1; i++) {
                float u = look * 3 + i * 5;
                Begin(u - 1.6f, -14 + magnitude(i));
                Q(u, -15.4f, u + 1.6f, -14 + magnitude(i));
                Q(u + 1.6f, -8, u + look * 2, -6.8f - magnitude(i));
                Q(u - 1.4f, -8, u - 1.6f, -14 + magnitude(i));
                Fill(trim);
            }
        } else if (dog) {
            Begin(-18, 2);
            B(-17, -10, -14, -16, -2, -16);
            B(12, -17, 17, -11, 18, 0);
            Q(22, 14, 3, 15);
            Q(-20, 17, -18, 2);
            Fill(fur);
        } else if (bunny) {
            Begin(-15, -4);
            Q(-13, -16, 0, -15);
            Q(12, -16, 15, -5);
            B(18, 1, 25, 11, 8, 14);
            Q(-22, 18, -18, 4);
            Q(-17, -1, -15, -4);
            Fill(fur);
        } else {
            Begin(-15, -4);
            Q(-14, -16, 0, -14);
            Q(16, -16, 15, 0);
            Q(13, 16, -1, 15);
            Q(-14, 14, -15, -4);
            Fill(0x513348);
        }
        float vis = Sat(2 * (front + .35f));
        float muzzle = look * (sheep ? 10 : cat ? 14 : bunny ? 12 : 15);
        float dy = 1.3f * m.LookY() + board;
        if (vis > 0) {
            if (dog) {
                Begin(look * 6 - 1, -14);
                Q(muzzle - 2, -10, muzzle - 5, 6);
                L(muzzle + 6, 7);
                Q(muzzle + 1, -6, look * 6 + 2, -14);
                Fill(cream);
                if (front > 0) {
                    float ex = look * 10 - 7.5f;
                    Begin(ex - 5, -4);
                    B(ex + 1, -14, ex + 8, -7, ex + 6, 1);
                    Q(ex + 5, 9, ex - 5, 6);
                    Q(ex - 8, 3, ex - 5, -4);
                    Fill(0x9d5033);
                }
            }
            for (int i = -1; i <= 1; i += 2) {
                float size = Sat(2.4f * (front - .73f * look * i + .29f));
                float x = look * (cat     ? 11
                                  : sheep ? 7.3f
                                          : 9.6f) +
                          i * (sheep ? 6.6f : 8.1f) * (.75f + .25f * front);
                float y = (bunny ? .95f : -.4f) + dy;
                if (size < .02f)
                    continue;
                float cheekLimit = sheep ? 11.5f : cat ? 17.5f : 15.5f;
                float cheekX = bigger(-cheekLimit, smaller(cheekLimit, x + i * 3));
                Dot(sheep ? 0xf8a591 : rose, cheekX, y + 4.4f, size * 2.35f, 1.22f);
                if (dog || sheep) {
                    Begin(x - 1.8f, y - 6.2f);
                    Q(x, y - 7.6f, x + 1.25f, y - 6.5f);
                    Stroke(cream, 1.32f);
                }
                Eye(x, y, size * (bunny ? 3.5f : cat ? 4.7f : 4.08f), cat ? 5 : 4.6f, m.Facing());
            }
            float x0 = muzzle, y0 = (sheep ? 7 : dog ? 6 : 5) + dy;
            float w = (dog ? 9 : cat ? 7 : 5.7f) * vis;
            Begin(x0 - w, y0 + .65f);
            Q(x0 - w * .62f, y0 - 3, x0, y0 - 1.25f);
            Q(x0 + w * 1.1f, y0 - 3, x0 + w, y0 + 2.2f);
            Q(x0 + w * .92f, y0 + 7, x0, y0 + 7);
            Q(x0 - w * 1.32f, y0 + 7, x0 - w, y0 + .65f);
            Fill(sheep ? 0xfbc9aa : bunny ? white : cream);
            if (dog) {
                float pant = 3 + 2 * m.Run() + 1.2f * S(10 * time);
                Begin(x0 - 2.7f, y0 + 3);
                B(x0 - 3, y0 + pant + 6, x0 + 3, y0 + pant + 6, x0 + 2.7f, y0 + 3);
                Fill(0xf45473);
            }
            Begin(x0 - 3 * vis, y0 + 2);
            Q(x0 - 1, y0 + 4.1f, x0, y0 + 1.8f);
            Q(x0 + 1, y0 + 4, x0 + 3 * vis, y0 + 2);
            Stroke(ink, .89f);
            float nose = (dog ? 3.9f : 2.2f) * vis;
            Begin(x0 - nose, y0 - .75f);
            Q(x0, y0 - 2.6f, x0 + nose, y0 - .75f);
            Q(x0, y0 + (dog ? 6.4f : 3.85f), x0 - nose, y0 - .75f);
            Fill(dog ? ink : 0xb94852);
            if (cat)
                for (int i = -1; i <= 1; i += 2)
                    if (i * look < .72f) {
                        float start = x0 + 6 * i;
                        Begin(start, y0 + 1);
                        Q(start + i * 6, y0, start + i * 16, y0 - 1.5f);
                        Stroke(line, .72f);
                        Begin(start, y0 + 3);
                        Q(start + i * 8, y0 + 4, start + i * 15, y0 + 5.6f);
                        Stroke(line, .72f);
                    }
        }
        if (sheep) {
            Begin(-15, -7);
            Q(-19, -14, -11, -15);
            Q(-6, -22, -1, -17);
            Q(6, -22, 11, -15);
            Q(18, -15, 15, -7);
            Q(11, -3, 6, -8);
            Q(1, -2, -4, -7);
            Q(-11, -1, -15, -7);
            Fill(fur);
        }
        if (dog)
            for (int i = -1; i <= 1; i += 2)
                if (i * look <= .42f && front >= -.25f)
                    Ear(i);
        g.restore();
    }
    void ProjectFace() {
        if (depthTuck <= 0)
            return;
        float depth = Sat(headDepth * 1.35f);
        g.scale(Blend(1, .32f + .59f * (float)sqrt(depth), depthTuck),
                Blend(1, .18f + .82f * depth, depthTuck));
    }
    // A continuous coat, with the markings moving along arcs of latitude.
    // Clip at the silhouette so a stripe tapers off as it goes out of view.
    void RollingCoat() {
        g.save();
        float r = depthTuck;
        float w = kind == 5 ? 24 : kind == 2 ? 21 : 19.5f;
        g.translate(0, Blend(5, 1, r));
        float scale = Blend(.54f, 1, r);
        g.scale(scale, scale);
        Begin(-w, 2);
        B(-w - 1, -12, -10, -20, 0, -19);
        B(13, -20, w + 2, -8, w, 4);
        B(w - 1, 16, 11, 20, 0, 20);
        B(-11, 20, -w, 14, -w, 2);
        Fill(fur);
        if (kind == 5)
            Stroke(0xa5bdce, 1);
        g.clip();
        if (kind == 0) {
            for (int j = 0; j < 6; j++) {
                float a = pitch - 1.4f - j * .49f, face = C(a);
                if (face <= 0)
                    continue;
                float y = 19 * S(a), h = 2.25f * face;
                for (int i = -1; i <= 1; i += 2) {
                    float end = i * (j % 2 == 0 ? 2 : 6);
                    Begin(i * 21, y * .46f - 2 * h);
                    Q(i * 13, y - h, end, y);
                    Q(i * 13, y + 2 * h, i * 21, y * .46f + 2 * h);
                    Fill(trim);
                }
            }
        } else if (kind == 1) {
            float a = pitch - 2.3f;
            if (C(a) > 0) {
                float y = 17 * S(a), h = C(a) * 10;
                Begin(-16, y);
                Q(-12, y - h * 2, 3, y - h);
                Q(15, y + h, 1, y + h);
                Q(-18, y + h * 2, -16, y);
                Fill(trim);
            }
            if (C(pitch - 1.35f) > 0) {
                float y = 18 * S(pitch - 1.35f);
                Begin(-21, y * .56f);
                Q(0, y * 1.4f, 21, y * .56f);
                Stroke(0x288e8b, 3 * C(pitch - 1.35f));
            }
        } else {
            int tint = kind == 2 ? 0xffaec1 : kind == 4 ? 0xffbc69 : kind == 5 ? 0xb2cde3 : line;
            for (int j = 0; j < 5; j++) {
                float a = pitch - 1.6f - j * .58f;
                if (C(a) <= 0)
                    continue;
                float y = 18 * S(a);
                for (int i = -1; i <= 1; i++) {
                    float x = 9 * i + (j % 2) * 3;
                    if (kind == 2)
                        Dot(tint, x, y, 1.8f, C(a) * 1.6f);
                    else {
                        Begin(x - 3, y);
                        Q(x, y + C(a) * 4, x + 3, y);
                        Stroke(tint, .91f);
                    }
                }
            }
        }
        float belly = pitch + 1.43f;
        if (C(belly) > 0) {
            float y = 19 * S(belly), h = 14 * C(belly);
            Begin(-12, y);
            B(-13, y - h, 0, y - h * 1.6f, 11, y - h * .22f);
            B(16, y + h, -8, y + h * 1.7f, -12, y);
            Fill(kind == 2 ? 0xffa6b7 : kind == 3 || kind == 5 ? white : cream);
        }
        g.restore();
    }
    void Mammal() {
        if (depthTuck > 0) {
            Tail();
            bool fore = Folded(0, 15, 10).z > 0, back = Folded(0, 15, -9).z > 0;
            for (int i = -1; i <= 1; i += 2) {
                if (!fore)
                    Leg(i, true, true);
                if (!back)
                    Leg(i, false, true);
            }
            if (depthTuck < .95f)
                Trunk();
            RollingCoat();
            for (int i = -1; i <= 1; i += 2) {
                if (back)
                    Leg(i, false, false);
                if (fore)
                    Leg(i, true, false);
            }
            if (headDepth > .06f)
                MammalHead();
            return;
        }
        if (co >= 0)
            Tail();
        int near = sn > 0 ? -1 : 1;
        for (int j = 0; j < 2; j++) {
            int i = j == 0 ? -near : near;
            Leg(i, false, j == 0);
            if (board < .001f && Work(i) < .01f && ((j == 0 && !FacingViewer()) || co < -.24f))
                Leg(i, true, true);
        }
        if (co < -.24f)
            MammalHead();
        Trunk();
        if (co < 0)
            Tail();
        if (board < .001f) {
            if (FacingViewer() || Work(-near) >= .01f)
                Leg(-near, true, magnitude(sn) > .52f && grip > .08f);
            if (co >= -.24f || Work(near) >= .01f)
                Leg(near, true, false);
        }
        if (co >= -.24f)
            MammalHead();
        Keyboard();
        if (board >= .001f) {
            Leg(-near, true, false);
            Leg(near, true, false);
        }
    }
    bool FacingViewer() { return co > .82f; }

    // Wings share one uninterrupted contour. The three primaries fan out at
    // different lengths. The shoulder stays on the breast during a peck.
    void Wing(int side, bool duck, bool far) {
        float hit = WingHit(side),
              flap = duck ? .19f + .28f * S(phase + .54f * side) : .46f + .34f * S(phase);
        float raise = walk * flap + (side < 0 || m.Both() ? m.Raise(side) * 1.55f : 0) + .34f * m.Curious() + .77f * m.Joy() +
                      .15f * S(time * 2.7f + side);
        V a = Body(side * (duck ? 14 : 11), ht + (duck ? 6 : 4), 3);
        a += P(sn * hit * 4, hit * 3);
        V b = Body(side * ((duck ? 24 : 21) + 11 * S(raise)), ht + (duck ? 17 : 15) - 14 * (1 - C(raise)),
                   duck ? -14 : -13);
        b += P(-sn * (duck ? 5 : 3), 0);
        // Phase offset and a longer downstroke keep the shoulder attached in flight.
        float stroke = m.Beat() + (duck ? .16f : .09f) * side;
        b = Mix(b, a + P(side * (15 + 4 * C(stroke)) - sn * 4, -4 + (duck ? 17 : 15) * S(stroke)), air);
        // A bird dips its chest and sweeps a short folded wing. The feather
        // tips fan around the joint, never through the eyes or the beak.
        V tap = Reach(side);
        tap.y = bigger(a.y + 9, tap.y - 1);
        tap.x = Blend(tap.x, a.x + side * 3, .17f);
        b = Mix(b, tap, hit);
        b = Mix(b, Key(side), board);
        b = Mix(b, a + P(3 * side, 9), tuck);
        if (depthTuck > 0) {
            float x = duck ? 15 : 12;
            a = Mix(a, Folded(x * side, -4, 5), depthTuck);
            b = Mix(b, Folded((x + 4) * side, 9, -6), depthTuck);
        }
        V t = a + joints.Move(side < 0 ? 17 : 18, b - a, time, duck ? 29 : 39, .69f);
        t = Mix(t, b, bigger(air * .78f, bigger(depthTuck, bigger(board, hit))));
        t = Within(a, t, Blend(duck ? 22 : 21, 17.5f, hit));
        V axis = t - a, across = Perp(Unit(axis)) * side;
        if (axis.x * axis.x + axis.y * axis.y < 4)
            across = P(-side, 0);
        V u = Mix(a, t, .51f) - across * 4;
        Link(chest, a, 0xffad29);
        Link(a, u, 0xeb4c80);
        Link(u, t, 0x33b5ec);
        int feather = duck ? (far ? 0xc1d4e5 : white) : (far ? 0x933d36 : 0xc55330);
        int shaft = duck ? 0x789bbb : 0x90352b;
        float breadth = (duck ? 7.4f : 7.8f) - 2.6f * hit - 2 * tuck;
        V n = across * breadth;
        V p0 = a - axis * .1f + n * .6f, p1 = t - n * .58f + axis * .16f, p2 = t + n * .14f,
          p3 = t + n * .78f - axis * .18f;
        V notch1 = Mix(a, t, .68f) - n * .03f, notch2 = Mix(a, t, .61f) + n * .56f;
        Begin(p0);
        B(a - axis * .41f - n * .61f, a + axis * .06f - n * 1.31f, p1);
        Q(t + axis * .06f - n * .06f, notch1);
        Q(t + n * .1f, p2);
        Q(t + n * .52f - axis * .1f, notch2);
        L(p3);
        B(t - axis * .48f + n * 1.17f, a + n * 1.13f, p0);
        Fill(feather);
        if (duck) {
            Begin(a - axis * .04f - n * .72f);
            Q(a + axis * .06f - n * 1.43f, p1);
            Stroke(0xacc5d7, .81f);
        }
        Begin(p0);
        B(a + n * 1.13f, t - axis * .48f + n * 1.17f, p3);
        L(notch2);
        Q(t + n * .52f - axis * .1f, p2);
        L(notch1);
        Q(t + axis * .06f - n * .06f, p1);
        Stroke(shaft, .94f);
        if (!duck) {
            Begin(a - axis * .2f - n * .41f);
            Q(a + axis * .18f - n * .7f, a + axis * .53f - n * .35f);
            Q(a + axis * .3f - n * .32f, a + axis * .18f);
            Q(a + axis * .32f, a + axis * .4f + n * .3f);
            Q(a + axis * .16f + n * .61f, a - axis * .16f + n * .38f);
            Q(a - axis * .47f, a - axis * .2f - n * .41f);
            Fill(0xef893c);
        }
    }
    // The two jaws meet at the hot spot. The local bill vector is shared
    // by the neck solver and the profile drawing.
    V BillTip(bool duck){return P(look*(duck?15:12)+m.BillSide()*10,6.5f+1.6f*m.LookY());}
    void CloseBill(bool duck){
        V tip=BillTip(duck);
        g.save();
        g.translate(tip.x,tip.y);g.scale(m.BillSide(),1);
        float open=3.4f*S(dip*3.141593f);
        if(!duck){
            Begin(-12,-2);B(-5,1,-9,10,-14,6);Q(-16,4,-12,-2);Fill(0xda2f46);
        }
        Begin(duck?-17:-12,-1);
        Q(-9,duck?6:4,0,open);L(-1,-.8f+open);L(-10,-2);Fill(0xdd6623);
        Begin(duck?-18:-14,-1);
        Q(-13,duck?-8:-10,-6,-4);Q(-3,-2,0,-open);
        Q(-7,1,-12,-.4f);Fill(duck?0xffb523:0xff9827);
        Begin(-12,-.5f);Q(-6,.6f,0,-open);Stroke(0xad4920,.9f);
        Dot(0xbc5721,-9,-3.1f,.86f,.55f);
        g.restore();
    }
    void BirdHead(bool duck) {
        g.save();
        g.translate(head.x, head.y);
        ProjectFace();
        float nod = (duck ? 14 : -9) * m.Curious() + 4 * m.Steer() + 3 * S(phase) * walk;
        g.rotate(nod * (1 - dip) * (1 - lie) + 57.29578f * pitchBill - fall * lie * 92);
        float turn = look, peck = dip + m.Keyboard() * .38f, dy = 1.6f * m.LookY();
        if (duck) {
            // A low forehead, swept quiff, generous white cheeks and a wide bill.
            Begin(-18, 3);
            Q(-19, -11, -6, -14);
            Q(-9, -17, -13, -18);
            Q(-7, -21, -1, -17);
            Q(-1, -20, -4, -22);
            Q(4, -22, 5, -15);
            B(18, -13, 19, -3, 18, 4);
            B(23, 16, 6, 16, -3, 15);
            Q(-23, 16, -18, 3);
            Fill(white);
            Begin(-18, 3);
            Q(-19, -11, -6, -14);
            Q(-9, -17, -13, -18);
            Q(-7, -21, -1, -17);
            Q(-1, -20, -4, -22);
            Q(4, -22, 5, -15);
            B(18, -13, 19, -3, 18, 4);
            Stroke(0x97b2cd, .94f);
            Begin(-12, -10);
            Q(-8, -14, -4, -13);
            Stroke(0xd0e1ec, 1);
            for (int i = -1; i <= 1; i += 2) {
                float x = turn * 10 + i * 9.3f * (1 - .22f * magnitude(turn)),
                      f = Sat(1.7f - i * turn * 1.44f);
                Eye(x, 1 + dy, 3.8f * f, 4.15f, m.Facing());
                Dot(0xffb5a1, x + 1.3f * i, 5.55f + dy, 3 * f, 1.43f);
            }
            if (dip > .04f) {
                CloseBill(true);
                g.restore();
                return;
            }
            float x0 = turn * 15, y = dy + 4.4f;
            Begin(x0 - 8, y + 1);
            Q(x0 - 7, y + 6.6f + peck * 2, x0 + 3, y + 6);
            Q(x0 + 8, y + 6, x0 + 9, y + 1);
            Fill(0xe46523);
            Begin(x0 - 9, y);
            Q(x0 - 5, y + .2f, x0 - 4, y - 2.1f);
            Q(x0, y - 4, x0 + 4, y - 2);
            Q(x0 + 6, y + .1f, x0 + 9, y);
            Q(x0 + 12, y + 4, x0, y + 3.7f);
            Q(x0 - 12, y + 4, x0 - 9, y);
            Fill(0xffb523);
            Begin(x0 - 7, y + 3);
            Q(x0, y + 4.5f, x0 + 7, y + 3);
            Stroke(0xbb5525);
            for (int i = -1; i <= 1; i += 2)
                Dot(0xcf7421, x0 + 3 * i, y - .42f, .74f, .52f);
        } else {
            // Hen: a high swept comb, an ivory hackle with pointed edges, a
            // tiny triangular beak and a red wattle. No duck-bill geometry.
            Begin(-14, 0);
            Q(-14, -14, 0, -15);
            Q(13, -15, 14, -1);
            Q(14, 8, 19, 12);
            L(13, 11);
            L(12, 16);
            L(8, 14);
            L(5, 19);
            L(1, 16);
            L(-3, 19);
            L(-7, 15);
            L(-12, 16);
            L(-13, 11);
            L(-19, 12);
            Q(-14, 8, -14, 0);
            Fill(0xffedc4);
            float swing =
                joints.Move(2, P(-m.DriftX() * 6 - 1.6f * m.Steer(), S(phase) * walk), time, 26, .55f).x;
            Begin(-10, -11);
            Q(-16 + swing, -21, -9 + swing, -21);
            Q(-5 + swing, -21, -5 + swing, -17);
            B(-6 + swing, -28, 6 + swing, -28, 4 + swing, -18);
            B(10 + swing, -27, 15, -18, 9, -12);
            Q(3, -9, -10, -11);
            Fill(0xec384b);
            for (int i = -1; i <= 1; i += 2) {
                float x = turn * 8 + i * 6.3f * (1 - .17f * magnitude(turn)),
                      f = Sat(1.64f - i * turn * 1.53f);
                Eye(x, -1 + dy, 3.9f * f, 4.75f, m.Facing());
                Begin(x - 2.4f * i, -4.7f + dy);
                Q(x + 2 * i, -7 + dy, x + 4.15f * i, -5.7f + dy);
                Stroke(ink, .98f);
                Dot(0xf99857, x + i * 2, 4.5f + dy, 1.94f * f, 1.22f);
            }
            if (dip > .04f) {
                CloseBill(false);
                g.restore();
                return;
            }
            float x0 = turn * 12, y = dy + 4;
            Begin(x0, y);
            B(x0 + 10, y + 6, x0 - 5, y + 15, x0 - 3.5f, y + 8);
            Q(x0 - 4, y + 5, x0, y);
            Fill(0xda2f46);
            Begin(x0 - 4.9f, y);
            Q(x0, y - 5, x0 + 4.8f, y);
            L(x0 + turn * 6.5f, y + 6 + peck);
            Fill(0xff9827);
            Begin(x0 - 3.5f, y + 1.4f);
            Q(x0, y + 1, x0 + 4, y + .7f);
            Stroke(0xb64327);
        }
        g.restore();
    }
    void BirdFeet(bool duck) {
        for (int i = -1; i <= 1; i += 2) {
            float travel, lift;
            StepArc(phase + (i < 0 ? 3.141593f : 0), run, walk, travel, lift);
            V root = Body(7 * i, ht + 13, 0),
              toe = Body(i * (duck ? 9 : 6), 26 - lift * .56f - 5 * bigger(m.Flight(), air) - 6 * m.Curl(),
                         travel * .7f + 2);
            toe = Mix(toe, root + P(i * 2 - sn * 7, 7 + S(m.Beat() - .55f)), air);
            if (lie > 0) toe = Mix(toe, root + P(i * 4 + fall * 3, 18 + i * 2 + i * 3 * m.Kick()), lie);
            toe = Mix(toe, root + P(i * 2, 3), tuck);
            if (depthTuck > 0) {
                root = Mix(root, Folded(i * 6, 9, 0), depthTuck);
                toe = Mix(toe, Folded(i * 7, 15, 3), depthTuck);
            }
            Link(hip, root, 0xf1556a);
            Link(root, toe, 0x24b7df);
            Begin(root);
            L(toe);
            Stroke(0xe38227, duck ? 3.4f : 2);
            float x = toe.x, z = toe.y;
            if (duck) {
                Begin(x - 2 * i, z - 1);
                Q(x + 4 * i, z - 2, x + 8 * i, z + 2);
                L(x + 6 * i, z + 2);
                Q(x + 5 * i, z + 5, x - 3 * i, z + 3);
                Q(x - 5 * i, z, x - 2 * i, z - 1);
                Fill(0xff9928);
            } else {
                Begin(x - 3 * i, z + 1);
                L(x, z);
                L(x + 6 * i, z + 1.3f);
                Stroke(0xf08d22, 1.8f);
                Begin(x, z);
                L(x + 1.6f * i, z + 2.7f);
                Stroke(0xf08d22, 1.68f);
            }
        }
    }
    void Bird() {
        bool duck = kind == 5;
        float y = ht + (duck ? 9 : 7);
        int near = sn > 0 ? -1 : 1;
        bool rear = magnitude(sn) > .31f && board < .01f && WingHit(-near) < .01f;
        bool feetAbove = depthTuck > .6f && Folded(0, 15, 3).z > 3;
        if (!feetAbove)
            BirdFeet(duck);
        float side = Blend(-sn, fall, lie);
        if (!duck) {
            g.save();
            g.translate(14 * side, y - 1);
            g.rotate(side * (72 + 6 * S(time * 3) + 42 * lie));
            Begin(-8, 0);
            Q(-11, -22, -3, -21);
            Q(0, -21, -1, -11);
            Q(7, -24, 11, -18);
            Q(12, -14, 6, -9);
            Q(14, -12, 16, -6);
            Q(15, 1, -2, 7);
            Fill(0x28515b);
            Begin(-1, -9);
            Q(4, -13, 7, -15);
            Stroke(0x4f8283, 1.4f);
            g.restore();
        } else {
            Begin(10 * side, y - 4);
            Q(25 * side, y + 1, 33 * side, y - 11);
            Q(34 * side, y + 4, 18 * side, y + 10);
            Fill(0xd8e8f4);
        }
        if (rear)
            Wing(-near, duck, true);
        Begin(0, y - 14);
        if (duck) {
            B(14, y - 15, 26, y - 11, 24, y + 1);
            B(22, y + 15, 13, y + 16, 0, y + 16);
            B(-17, y + 17, -26, y + 10, -25, y - 1);
            Q(-23, y - 13, 0, y - 14);
            Fill(white);
            Stroke(0x9ebcd3, 1.05f);
            Begin(-21, y + 9);
            Q(-3, y + 21, 19, y + 10);
            Q(10, y + 19, -11, y + 15);
            Fill(0xdce9f4);
        } else {
            B(21, y - 17, 25, y + 15, 5, y + 15);
            B(-24, y + 18, -22, y - 16, 0, y - 14);
            Fill(fur);
            for (int j = -1; j <= 1; j++) {
                float xx = j * 5 + sn * 5;
                Begin(xx - 1.6f, y + 8);
                Q(xx, y + 11, xx + 1.6f, y + 8);
                Stroke(0xffc073, 1.15f);
            }
        }
        if (board > .001f) {
            BirdHead(duck);
            Keyboard();
        }
        if (depthTuck > 0)
            RollingCoat();
        if (feetAbove)
            BirdFeet(duck);
        if (!rear)
            Wing(-near, duck, false);
        Wing(near, duck, false);
        if (board <= .001f && headDepth > .06f)
            BirdHead(duck);
    }

    // Four pairs, from the longest outer feelers to the two near the chin.
    // A travelling bend runs outwards. A second spring lets the end curl
    // after the base has already changed course.
    void Arm(int side, int slot) {
        int id = slot + (side > 0 ? 4 : 0);
        bool work = slot == 0;
        float wave = time * (3.25f + 1.6f * walk) + slot * 1.48f + side * .79f;
        float swing = S(wave), curl = C(wave + .68f);
        float catchUp = Work(side);
        float stretch = work ? bigger(catchUp, walk * Sat(.13f + side * m.Facing()) * .86f) : 0;
        stretch *= (1 - board) * (1 - tuck);
        float dx = (43 - slot * 11.15f + 3.2f * swing) * (1 - .29f * m.Nap() - .25f * m.Curl());
        V a = head + P(side * (15 - 4 * slot), 13 + slot * .78f);
        if (depthTuck > 0)
            a = Mix(a, Folded(side * (14 - 4 * slot), 7, 3), depthTuck);
        V tip = P(side * dx, ht + (slot == 0 ? 1 : slot == 1 ? 13 : slot == 2 ? 23 : 29) + 4.8f * curl);
        tip.x -= m.DriftX() * (13 + 2 * slot);
        tip.y -= m.DriftY() * (15 + slot);
        if (work) {
            tip = Mix(tip, a + P(side * 18, -17), m.Raise(side) * (1 - grip));
            V tipTarget = Reach(side);
            tipTarget.y = bigger(a.y + 3, tipTarget.y);
            tip = Mix(tip, tipTarget, stretch);
        }
        tip = Mix(tip, work ? Key(side) : P(side * (19 + slot * 5), 8 - slot * 2 + 3.4f * swing), board);
        V soft = a + joints.Move(4 + id, tip - a, time, work ? 32 : 21 + slot, .62f);
        tip = Mix(soft, tip, bigger(board, stretch));
        V coil = P(side * (20 - 5 * slot), ht + 4 + slot * 3);
        if (depthTuck > 0)
            coil = Folded(side * (20 - 5 * slot), 8 + slot * 3, -4 + slot * 3);
        if (lie > 0) tip = Mix(tip, P(side * (30 - slot * 6), 16 + slot * 6 + 5 * curl * m.Kick()), lie);
        tip = Mix(tip, coil, tuck);
        tip = Within(a, tip, work ? 43 : 39);
        if (tip.x * tip.x + tip.y * tip.y > 3721)
            tip = Unit(tip) * 61;
        V b = a + P(side * (4 + 4 * C(wave - .75f)), 14 + 4 * S(wave - 1.6f));
        V c = tip + P(side * (slot == 3   ? -10
                              : slot == 2 ? -11
                                          : -8 + 4 * swing),
                      slot == 3 ? 2 : 11 + 4 * C(wave));
        if (work) {
            b = Mix(b, Mix(a, tip, .34f) + P(side * 6, 10), stretch);
            c = Mix(c, Mix(a, tip, .85f) + P(-side * 6, -8 * S(wave)), stretch);
        }
        b = Mix(b, work ? P(side * 16, 6) : P(side * 21, 14), board);
        c = Mix(c, work ? P(side * 10, 8) : P(side * 33, 14), board);
        c = tip + joints.Move(12 + id, c - tip, time, 23 + slot, .74f);
        b = Mix(b, a + P(side * 8, 12), tuck);
        c = Mix(c, tip + P(-side * 9, 10), tuck);
        if (depthTuck > 0) {
            b = Mix(b, Folded(side * (21 - 4 * slot), 22, 7), depthTuck);
            c = Mix(c, Folded(side * (12 - 5 * slot), 22, -4), depthTuck);
        }
        Link(head, a, 0x68bfca);
        for (int j = 0; j <= 24; j++) {
            float q = j / 24.0f;
            spine[j] =
                Bezier(a, b, c, tip, q) + P(2.4f * S(wave + q * 6), 3.2f * C(wave - 5 * q)) *
                                              (S(q * 3.141593f) * (1 - board) * (1 - stretch) * (1 - tuck));
            if (j > 0 && j % 3 == 0)
                Link(spine[j - 3], spine[j], work ? 0x0dccee : 0xbc5ae9);
        }
        int tone = slot == 1 ? 0xcf326f : slot == 2 ? 0xf34a81 : fur;
        Ribbon(24, 6.45f, 2.1f, tone, .85f);
        float sign = side * (work && board > .52f ? -1 : 1);
        Begin(spine[11] + edge[11] * sign);
        for (int j = 12; j <= 23; j++)
            L(spine[j] + edge[j] * sign);
        for (int j = 23; j >= 11; j--)
            L(spine[j] + edge[j] * (sign * (1 - .5f * S((j - 11) * .252f))));
        Fill(0xffafbf);
        if (slot != 1) {
            Begin(spine[7] - edge[7] * sign);
            for (int j = 8; j <= 22; j++)
                L(spine[j] - edge[j] * sign);
            Stroke(0xd73571, .96f);
            for (int j = 14; j <= 22; j += 4) {
                V spot = spine[j] + edge[j] * (sign * .49f);
                Dot(0xffdfd3, spot.x, spot.y, (25 - j) * .076f + .61f, 1.09f);
            }
        }
    }
    void Octopus() {
        bool armsAbove = depthTuck > .55f && Folded(0, 16, 3).z > 0;
        if (armsAbove)
            RollingCoat();
        for (int j = 1; j <= 3; j++)
            for (int side = -1; side <= 1; side += 2)
                Arm(side, j);
        Keyboard();
        Arm(-1, 0);
        Arm(1, 0);
        if (depthTuck > 0 && !armsAbove)
            RollingCoat();
        if (headDepth <= .06f)
            return;
        // A soft scalloped mantle merges into the roots of all eight arms.
        g.save();
        g.translate(head.x, head.y);
        ProjectFace();
        g.rotate(10 * m.Curious() - 6 * m.DriftX());
        float squash = .047f * S(time * 4) + .11f * m.Landing() + .087f * m.Windup();
        g.scale(1 + squash, 1 - squash);
        Begin(-20, 3);
        B(-25, -13, -13, -23, 1, -22);
        B(17, -23, 25, -8, 20, 6);
        Q(18, 12, 25, 15);
        Q(19, 19, 13, 15);
        Q(6, 19, 1, 16);
        Q(-6, 19, -12, 15);
        Q(-16, 19, -24, 15);
        Q(-18, 10, -20, 3);
        Fill(fur);
        Begin(-14, -10);
        Q(-12, -16, -6, -16);
        Stroke(0xffc7cf, 2.1f);
        Dot(0xffced7, -2, -17, .95f, 1.04f);
        float ox = look * 10, oy = 1.5f * m.LookY() + board;
        for (int i = -1; i <= 1; i += 2) {
            float x = ox + i * 9.3f;
            Eye(x, oy, 5.25f, 6.12f, m.Facing());
            Dot(0xe63c74, x + i * 4.4f, oy + 6, 3, 1.55f);
            Begin(x - 2, oy - 8.4f);
            Q(x, oy - 10, x + 1.6f, oy - 9);
            Stroke(0xc73771, .87f);
        }
        float smile = 1.8f + 1.5f * walk + 2 * m.Joy() + 1.5f * magnitude(m.Paw());
        Begin(ox - 3.1f, oy + 5);
        Q(ox, oy + 6, ox + 3.1f, oy + 5);
        Q(ox, oy + 7 + 2 * smile, ox - 3.1f, oy + 5);
        Fill(ink);
        if (smile > 2.6f)
            Dot(0xff9d9a, ox, oy + 6 + smile * .65f, 1.4f, .8f);
        g.restore();
    }
    void Keyboard() {
        if (board < .01f)
            return;
        g.save();
        g.translate(0, 18);
        g.scale(1, board);
        Begin(-30, 0);
        L(30, 0);
        L(35, 17);
        L(34, 20);
        L(-34, 20);
        L(-35, 17);
        Fill(0x877b74);
        Begin(-30, 0);
        L(30, 0);
        L(35, 17);
        L(-35, 17);
        Fill(0xdbd1bc);
        for (int row = 0; row < 4; row++)
            for (int j = 0; j < 15; j++) {
                bool space = row == 3 && j == 4;
                if (row == 3 && j > 4 && j < 10)
                    continue;
                float gap = 3.79f + row * .12f, y = 1.45f + row * 3.7f;
                float x = (j - 7.5f) * gap, w = gap * (space ? 6 : 1) - .69f;
                int side = x > 0 ? 1 : -1;
                bool pressed = row == 1 && magnitude(x + 1.5f - Key(side).x) < 1.9f && m.Stroke(side) > .8f;
                int fill = pressed                                    ? 0xffab37
                           : j == 0 && row == 0                       ? 0xcf6043
                           : j > 12 || j == 0 || (row == 3 && !space) ? 0xa9a89f
                                                                      : 0xfff9e8;
                g.rect(0x867c73, x, y, w + .28f, 3.54f);
                g.rect(fill, x, y, w, pressed ? 1.8f : 2.73f);
            }
        g.restore();
    }
    void Paint(int species, bool bones = false) {
        kind = species;
        time = m.Time();
        bool bird = kind == 4 || kind == 5, octo = kind == 2, rabbit = kind == 3;
        boneCount = 0;
        board = m.Keyboard();
        phase = m.Phase();
        rest = bigger(m.Sit(), board);
        lie = m.Faint();
        fall = m.FallSide();
        rest *= 1 - lie;
        tuck = m.Curl() * (1 - board);
        grip = m.Held() * (1 - board) * (1 - tuck);
        attack = bigger(magnitude(m.Paw()) * (1 - tuck) * (1 - board), grip);
        dip = bird && !m.Both() && m.Paw() >= 0 ? bigger(bigger(0, m.Paw()) * (1 - tuck) * (1 - board), grip) : 0;
        air = bird ? m.Flap() * (1 - tuck) * (1 - board) * (1 - attack + dip) * (1 - m.Faint()) : 0;
        wind = m.Windup() * (1 - tuck) * (1 - grip) * (1 - board);
        weight = WeightShift() * (1 - tuck) * (1 - grip) * (1 - board);
        if (bird && !m.Both() && m.Raise(1) > 0) weight = 0;
        walk = m.Walk() * (1 - m.Faint()) * (1 - board) * (1 - tuck) * (1 - m.Plant());
        run = m.Gallop() * walk * (1 - grip);
        fur = kind == 0   ? 0xff9634
              : kind == 1 ? 0xe9a046
              : octo      ? 0xff6598
              : rabbit    ? 0xd6d4f1
              : kind == 4 ? 0xdc6c31
              : kind == 5 ? white
                          : 0xffedcb;
        trim = kind == 0 ? 0xd55c22 : kind == 1 ? 0xbd6b33 : rabbit ? 0xb5b7d8 : 0xe9ca9e;
        line = kind == 0 ? 0xac4c25 : kind == 1 ? 0x944727 : rabbit ? 0x9395b5 : 0xb69276;
        blink = bigger(tuck, bigger(m.Blink(), Sat(m.Joy() * 5)));
        float yaw = m.Yaw() + m.Twirl(), neck = m.HeadYaw() + m.Twirl();
        float turn = m.Spin() * .017453293f, axis = S(m.RollYaw());
        bool headOn = magnitude(axis) < .7f;
        // Choose the axis once per wheel gesture. Following a pointer that
        // changes direction mid-turn must not flip the animal inside out.
        depthTuck = headOn ? tuck : 0;
        pitch = headOn ? turn : 0;
        if (tuck > 0) {
            float locked = headOn ? 0 : axis > 0 ? 1.5707963f : -1.5707963f;
            yaw += tuck * (float)atan2(S(locked - yaw), C(locked - yaw));
            neck += tuck * (float)atan2(S(locked - neck), C(locked - neck));
        }
        if (m.Dizzy() > 0) {
            yaw += m.Faint() * (float)atan2(-S(yaw), C(yaw));
            neck += m.Faint() * (float)atan2(-S(neck), C(neck));
        }
        float orient = octo ? .35f : bird ? .93f : 1;
        if (octo || bird) {
            yaw = orient * S(yaw);
            neck = orient * S(neck);
        } else
            neck -= .37f * S(neck);
        sn = S(yaw);
        co = C(yaw);
        // A locked profile is exactly side-on. Tiny differences around
        // cos(pi/2) must not move the tail across the torso between frames.
        if (!headOn && tuck > .995f && !bird && !octo) {
            sn = axis > 0 ? 1.f : -1.f;
            co = 0;
        }
        look = S(neck);
        front = C(neck);
        if (lie > 0 && !octo) {
            sn = Blend(sn, -fall * (bird ? .37f : .82f), lie);
            co = sqrtf(bigger(0, 1 - sn * sn));
        }
        float sway = S(phase) * walk, bounce = .5f * (1 - C(2 * phase - .65f)) * walk,
              bound = .5f * (1 - C(phase - 1.6f)) * walk;
        ht = .8f * S(3 * time) + 3 * m.Landing() - 2 * wind + (bird ? 2 : 1) * attack -
             2 * m.Flight() * (1 - grip);
        ht -= octo     ? 2 * S(3.4f * time)
              : rabbit ? bound * 13
              : bird   ? bounce * 2
                       : Blend(2 * bounce, bound * 7, run);
        ht = Blend(ht - m.Pounce() * 5, 0, tuck);
        if (air > 0) ht -= air * (3 + 1.6f * S(m.Beat() - .55f));
        if (m.Dizzy() > 0) ht = Blend(ht + 4 * m.Crouch(), bird ? (kind == 5 ? -9 : -7) : 0, lie);
        float roll = (headOn     ? 0
                      : axis > 0 ? turn
                                 : -turn) +
                     (kind == 5 ? .16f : .038f) * sway + .075f * S(17 * time) * m.Dizzy() + .037f * m.Paw() +
                     .112f * weight + (octo ? .17f : .025f) * m.DriftX() - .078f * m.Steer();
        roll *= 1 - dip;
        if (m.Dizzy() > 0) roll = roll * (1 - lie) + m.Flip();
        cs = C(roll);
        ss = S(roll);
        liftOff = m.RollJump() * 9 + m.Hop() + wind * (m.Both() ? 7 : 1.1f);
        liftOff -= (octo ? 0 : bird ? 11 : 13) * lie * lie;
        span = (bird || octo ? 3
                : rabbit     ? 10
                             : 13 + run * 3 * C(phase) + 1.4f * m.Push()) *
               (1 - .68f * rest) * (1 - .8f * tuck);
        hip = Body(-sway * 1.4f, 6 + ht + 5 * rest + 2 * run * S(phase - .8f) - 5 * grip, -span);
        chest = Body(sway * 1.4f, 2 + ht - 3 * rest + 8 * m.Nap() - 2 * run * S(phase - .8f) + 4 * attack,
                     span * .78f + 3 * attack);
        chest += P(weight * 3.4f * co, 0);
        hip += P(weight * 1.4f * co, 0);
        if (!bird && !octo) {
            // Round the spine and gather the hind feet into the tumble.
            hip = Mix(hip, headOn ? Folded(0, 1, -6) : P(-6 * Side(), 5), tuck);
            chest = Mix(chest, headOn ? Folded(0, 2, 6) : P(4 * Side(), 2), tuck);
        }
        if (lie > 0) {
            hip = Mix(hip, P(fall * 10, 0), lie);
            chest = Mix(chest, P(-fall * 8, 1), lie);
        }
        float nod = (bird ? 4 * dip : 3 * attack + grip) + board * (1.3f * S(m.TypingBeat() * 2) + 1);
        float baseY = octo ? -7 : bird ? kind == 5 ? -9 : -12 : -12 - 5 * rest;
        head = Body(0,
                    baseY + ht + (bird || octo ? 6 : 19) * m.Nap() + nod + 3 * m.Stretch() + 5 * tuck +
                        walk * S(phase - .65f),
                    span + 4 - 4 * wind + 3 * attack);
        head += P((octo ? m.DriftX() * (5 - 13 * grip) : 0) + weight * 4 * co,
                  m.Push() * 1.7f + (octo ? m.DriftY() * 3 : 0));
        if (!headOn && !bird && !octo)
            head = Mix(head, P(5 * Side(), -6), tuck);
        head = chest + joints.Move(0, head - chest, time, 41, .79f);
        pitchBill=0;
        if(dip>0){
            // Ground peck with planted feet. Lifting the object raises the neck
            // while the closed mandibles stay on the original grab point.
            float sign=m.BillSide(),ax=m.AimX(),ay=m.AimY()+liftOff;
            look=Blend(look,sign*.86f,dip);
            pitchBill=sign*dip*(.97f-.92f*grip);
            V d=BillTip(kind==5);
            billVector=P(d.x*C(pitchBill)-d.y*S(pitchBill),d.y*C(pitchBill)+d.x*S(pitchBill));
            V aim=P(ax*cs+ay*ss,ay*cs-ax*ss);
            head=Mix(head,Within(chest,aim-billVector,23),dip);
        }
        if(lie>0){
            // Place the cheek next to the shoulder. The back, not the crown,
            // supports the body. Let the head untuck before the feet return.
            V cheek=octo?P(-5*fall,-5):P(-fall*(bird?18:21),bird?1:3);
            cheek.y+=2*m.Kick()+2*S(3.141593f*lie);
            head=Mix(head,cheek,lie);
        }
        headDepth = Blend(1, C(pitch - .36f), depthTuck);
        if (depthTuck > 0)
            head = Mix(head, Folded(0, -6, 16), depthTuck);
        Link(hip, chest, 0xffad16);
        Link(chest, head, 0xffad16);
        g.save();
        g.translate(0, -liftOff);
        g.rotate(roll * 57.29578f);
        if (octo)
            Octopus();
        else if (bird)
            Bird();
        else
            Mammal();
        if (bones)
            Overlay();
        g.restore();
    }
};
} // namespace companion
