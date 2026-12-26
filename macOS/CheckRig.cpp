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
int main() {
    int frames = 0, locked = 0;
    int rates[] = {30, 60, 120};
    for (int hz : rates) {
        for (int species = 0; species < 7; species++) {
            companion::CursorMotion m{};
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
    printf("PASS %d native rig frames, 7 species, 30/60/120 Hz\n", frames);
}
