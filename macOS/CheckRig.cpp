#include "PetRig.hpp"
#include <stdio.h>
#include <stdlib.h>
#include <assert.h>

// Run the real rig without a display server. Keep this target out of DeskAlive.app.
// Cover irregular action changes, both scroll directions and the switch to typing.
struct Geometry {
    int depth = 0, items = 0;
    void save() { depth++; }
    void restore() { assert(--depth >= 0); }
    void rotate(float d) { assert(isfinite(d)); }
    void scale(float x, float y) { assert(isfinite(x + y)); }
    void translate(float x, float y) { assert(isfinite(x + y)); }
    void begin(float x, float y) { assert(isfinite(x + y)); }
    void line(float x, float y) { assert(isfinite(x + y)); }
    void cubic(float x, float y, float a, float b, float c, float d) {
        assert(isfinite(x + y + a + b + c + d));
    }
    void fill(int) { items++; }
    void stroke(int, float w) {
        assert(isfinite(w) && w > 0);
        items++;
    }
    void rect(int, float x, float y, float w, float h) {
        assert(isfinite(x + y + w + h));
        items++;
    }
    void dot(int, float x, float y, float w, float h) {
        assert(isfinite(x + y + w + h));
        items++;
    }
    void clip() {}
};
static void reactions(int hz) {
    using namespace companion;
    const Rectangle area{0, 0, 1800, 1024};
    const Point p{710, 410};
    const float dt = 1.f / hz;
    for (int direction = -1; direction <= 1; direction += 2) {
        CursorMotion m{};
        for (int j = 0; j <= hz * 3 / 4; ++j) {
            double a = direction * j * 9.15 / hz;
            Point q{700.f + int(90 * cos(a)), 400.f + int(90 * sin(a))};
            m.Step(q, area, 1.5f, dt, 0, 0);
        }
        assert(m.Dizzy() > 1.8f && m.Stars() == 0);
        for (int j = 0; j < hz * 3 / 4; ++j) m.Step(p, area, 1.5f, dt, 0, 0);
        assert(fabsf(m.Flip() - direction * 3.141593f) < .03f && m.Stars() > .95f);
        Geometry drawing{};
        for (int kind = 0; kind < 7; ++kind) {
            PetRig<Geometry> pose(drawing, m);
            pose.Paint(kind);
            float x = pose.head.x * pose.cs - pose.head.y * pose.ss;
            float y = pose.head.y * pose.cs + pose.head.x * pose.ss - pose.liftOff;
            assert(pose.lie > .99f && y > 3 && y < 15);
            if (kind != 2) assert(x * direction > 16 && pose.liftOff < -10);
        }
        if (direction > 0) m.Step(p, area, 1.5f, dt, 1, 0);
        else for (int j = 0; j < hz * 2; ++j) m.Step(p, area, 1.5f, dt, 0, 0);
        assert(m.Dizzy() == 0 && m.Stars() == 0 && m.Flip() == 0);
    }
    for (int mode = 0; mode <= 5; ++mode) {
        CursorMotion m{};
        m.reduced = mode == 5;
        m.Bird = true;
        for (int j = 0; j <= 2 * hz; ++j) {
            double a = j * (mode == 0 ? 3.5 : 10.) / hz;
            Point q{780.f + int(76 * cos(a)), 420.f + int(76 * sin(a))};
            m.Step(q, area, 1, dt, mode == 1, mode == 2, mode == 3,
                   mode == 4 ? Rectangle{700, 300, 90, 160} : Rectangle{});
            assert(m.Dizzy() == 0 && m.Joy() == 0);
            if (m.reduced) assert(m.Flap() == 0 && m.Hop() == 0);
        }
    }
    CursorMotion pet{};
    pet.Step(p, area, 1, dt, 0, 0);
    for (int j = 0; j < 2; ++j) {
        pet.Step(p, area, 1, dt, 1, 0);
        pet.Step(p, area, 1, dt, 0, 0);
        assert(j == 0 ? pet.Joy() == 0 : pet.Joy() > 1);
    }
    for (int species = 4; species <= 5; ++species) {
        CursorMotion m{};
        m.Bird = true;
        Geometry screen{};
        PetRig<Geometry> r(screen, m);
        for (int dir = -1; dir <= 1; dir += 2) {
            CursorMotion click{};
            click.Bird = true;
            PetRig<Geometry> bird(screen, click);
            for (int k = 0; k < hz/2; ++k) click.Step({650,450}, area, 1, dt, 0, 0);
            float x = 650 + dir * 48, startY = 0;
            for (int k = 0; k <= hz/2; ++k) {
                click.Step({x,450}, area, 1, dt, k == 0, 0);
                bird.Paint(species);
                if (k == 0) startY = bird.head.y;
                if (k == hz/5) {
                    auto b = bird.head + bird.billVector;
                    float y = b.y * bird.cs + b.x * bird.ss - bird.liftOff;
                    assert(bird.pitchBill * dir > .9f && bird.head.y - startY > 10 && y > 24 && y < 30);
                    assert(hypotf(b.x * bird.cs - b.y * bird.ss + click.X() - x, y + click.Y() - 450) < 1);
                }
            }
            assert(bird.dip == 0 && bird.pitchBill == 0);
        }
        float top = 100, bottom = -100;
        for (int j = 0; j < 4 * hz; ++j) {
            float t = j * dt;
            int down = t < .5f ? 0 : t < 1.6f ? 1 : t < 2 ? 0 : t < 2.6f ? 2 : 0;
            float x = int(360 + fminf(.75f, fmaxf(0,t-.85f))*200 + fminf(.92f, fmaxf(0,t-3))*850);
            m.Step({x, 450}, area, 1, dt, down, 0);
            r.Paint(species);
            if (t > .76f && t < 1.57f) {
                assert(r.dip > .95f && r.WingHit(-1) == 0 && r.WingHit(1) == 0);
                float bx = r.head.x + r.billVector.x, by = r.head.y + r.billVector.y;
                assert(hypotf(bx*r.cs - by*r.ss + m.X() - x, by*r.cs + bx*r.ss - r.liftOff + m.Y() - 450) < 2);
                if (t > 1.2f) assert(fabsf(r.pitchBill) < .13f && m.AimY() < 13);
            }
            if (t > 2.25f && t < 2.56f)
                assert(r.dip < .005f && r.WingHit(-1) > .99f && r.WingHit(1) == 0);
            if (t > 3.32f && t < 3.88f) {
                assert(m.Flap() > .94f);
                for (int k = 0; k + 1 < r.boneCount; ++k) if (r.skeleton[k].paint == 0xeb4c80) {
                    float d = r.skeleton[k+1].b.y - r.skeleton[k].a.y;
                    top = fminf(top, d);
                    bottom = fmaxf(bottom, d);
                }
            }
        }
        assert(bottom - top > 18);
        for (int j = 0; j < hz / 2; ++j) {
            m.Step({1300.f - j * 800 / hz, 450}, area, 1, dt, 1, 0);
            r.Paint(species);
            if (j * dt > .30f) assert(r.air > .9f && r.dip > .95f && r.WingHit(-1) == 0);
        }
    }
}

int main() {
    int frames = 0, locked = 0;
    int rates[] = {30, 60, 120};
    for (int hz : rates) {
        reactions(hz);
        for (int species = 0; species < 7; species++) {
            companion::CursorMotion m{};
            m.Bird = species == 4 || species == 5;
            Geometry screen{};
            companion::PetRig<Geometry> rig(screen, m);
            for (int j = 0; j < 1100; j++) {
                bool typing = j >= 640 && j < 820;
                int hold = (j >= 70 && j < 212) ? 1 : j == 245 ? 2 : j == 320 ? 4 : 0;
                int scroll = (j >= 370 && j < 520 && j % 7 == 0) ? (j < 460 ? 1 : -2) : 0;
                float px = j < 120 ? 600 : float(600 + int(380 * sin(j * 0.053))),
                      py = float(450 + int(75 * sin(j * .031)));
                if (j >= 640) {
                    px = 880;
                    py = 550;
                }
                m.Step({px, py}, {0, 0, 1200, 900}, 1, 1.f / hz, hold, scroll, typing);
                assert(m.X() >= 49 && m.X() <= 1151 && m.Y() >= 49 && m.Y() <= 851);

                screen.items = 0;
                rig.Paint(species, j % 2 == 0);
                assert(screen.depth == 0 && screen.items > 6 && rig.boneCount >= 5 && rig.boneCount < 160);
                if (species != 2 && species != 4 && species != 5 && m.Curl() > .995f &&
                    fabsf(sinf(m.RollYaw())) >= .7f) {
                    assert(rig.co == 0);
                    assert(rig.skeleton[2].paint == 0xab65ee);
                    locked++;
                }
                if (j == 800)
                    assert(m.Keyboard() > .95);
                if (j == 1020)
                    assert(m.Keyboard() == 0);
                frames++;
            }
        }
    }
    assert(locked > 0);
    puts("PASS reactions, birds, circular gestures, interruptions, hearts and Reduce Motion");
    printf("PASS %d native rig frames, 7 species, 30/60/120 Hz\n", frames);
}
