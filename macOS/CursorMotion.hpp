#pragma once
#include <math.h>

// Point-space port of the approved DeskAlive motion (Windows f251e22).
// All state is local to one actor. No input hooks, drawing or OS dependencies.
namespace companion {
template <typename T, typename U> inline auto bigger(T a, U b) { return a > b ? a : b; }
template <typename T, typename U> inline auto smaller(T a, U b) { return a < b ? a : b; }
template <typename T> inline T magnitude(T a) { return a < 0 ? -a : a; }
inline int sgn(int n) { return (n > 0) - (n < 0); }
struct Point {
    float X = 0, Y = 0;
};
struct Rectangle {
    float Left = 0, Top = 0, Width = 0, Height = 0;
    float Right() const { return Left + Width; }
    float Bottom() const { return Top + Height; }
    bool IsEmpty() const { return Width <= 0 || Height <= 0; }
    bool IntersectsWith(Rectangle b) const {
        return Right() > b.Left && b.Right() > Left && Bottom() > b.Top && b.Bottom() > Top;
    }
    bool operator!=(Rectangle b) const {
        return Left != b.Left || Top != b.Top || Width != b.Width || Height != b.Height;
    }
};
struct CursorMotion {
    int turns{}, gentle{}, previousButtons{};
    float t{}, x{}, y{}, vx{}, vy{}, dir{}, tail{}, stride{}, quiet{},
        tap = 9, roll = 9, dizzy{}, joy{}, nap{}, drag{}, run{}, impact{}, turnAt = -1, strokeAt = -1;
    float sx{}, sy{}, oldSpeed{}, rollSign{}, lookY{}, blinkAt = 2.3f, up{}, sit{}, wake = 8;
    bool both{};
    float fastUntil{}, travelSpeed{}, walk{}, gallop{}, flight{}, aimX{}, aimY{}, driftX{}, driftY{},
        settle{};
    float targetX{}, targetY{}, angle{}, omega{}, pace{}, fold{}, landFrom{}, landSpeed{}, upright{};
    float clickAge = 2, headingX{}, feedX{}, feedY{}, rollYaw{};
    bool following{}, pulling{};
    float push{}, steer{};
    float curious{}, pounceAge = 2, twirlAge = 2, twirlSign = 1;
    float Curious() const { return curious; }
    float Pounce() const { return pounceAge < .42f ? Sin(pounceAge * 7.48f) : 0; }
    float Twirl() const { return twirlAge < 1 ? twirlSign * Smooth(twirlAge) * 6.283185f : 0; }
    float Push() const { return push; }
    float Steer() const { return steer; }
    Rectangle monitor, oldMenu;
    int rail{};
    bool reduced = false;
    // A turn is measured on short chords. Coalescing tiny samples keeps
    // integer cursor coordinates from oscillating at high refresh rates.
    bool Bird{};
    float chordX{}, chordY{}, lastX{}, lastY{}, pathX{}, pathY{}, arc{}, arcTime{}, arcLength{}, sampleAge{};
    float flap{}, flapPhase{}, flipSign = 1, releaseTime = -2;
    Point released{};
    static constexpr float FaintSeconds = 2.1f;
    float Flap() const { return flap; }
    float Beat() const { return flapPhase; }
    float Rise() const { return Smooth(Clamp((FaintSeconds - dizzy - .07f) / .39f, 0, 1)); }
    float Return() const { return Smooth(Clamp((.61f - dizzy) / .51f, 0, 1)); }
    float Faint() const { return dizzy > 0 ? Rise() - Return() : 0; }
    float FallSide() const { return flipSign; }
    float BillSide() const { return headingX >= 0 ? 1 : -1; }
    float Crouch() const {
        if (dizzy <= 0) return 0;
        return Sin(3.141593f * Clamp((FaintSeconds - dizzy) / .17f, 0, 1));
    }
    float Kick() const {
        if (dizzy <= 0) return 0;
        float k = Clamp((FaintSeconds - dizzy - .46f) / .62f, 0, 1);
        return Sin(14 * k) * (1 - k) * (1 - k);
    }
    float Flip() const {
        if (dizzy <= 0) return 0;
        // Tip onto the back, settle, then rock up over the same shoulder.
        return flipSign * (3.141593f * Faint() + .096f * Kick() - .12f * Crouch());
    }
    float Hop() const {
        if (dizzy <= 0) return 0;
        return 4 * Sin(3.141593f * Rise()) + 6 * Sin(3.141593f * Return()) + bigger(0, 3 * Kick());
    }
    float Stars() const {
        if (dizzy <= 0) return 0;
        return Smooth(Clamp((FaintSeconds - dizzy - .53f) / .21f, 0, 1)) * Smooth(Clamp((dizzy - .55f) / .23f, 0, 1));
    }
    void ClearArc() {
        chordX = chordY = lastX = lastY = pathX = pathY = arc = arcTime = arcLength = sampleAge = 0;
    }
    void Swoon(float direction) {
        dizzy = FaintSeconds;
        flipSign = direction < 0 ? -1 : 1;
        turns = gentle = 0;
        twirlAge = pounceAge = 2;
        joy = 0;
        ClearArc();
    }
    void Circle(float dx, float dy, float dt) {
        sampleAge += dt;
        arcTime += dt;
        if (sampleAge > .13f || arcTime > 1.18f || magnitude(dx) + magnitude(dy) > 230) ClearArc();
        if (dx == 0 && dy == 0) return;
        chordX += dx;
        chordY += dy;
        float length = Norm(chordX, chordY);
        if (length < 6) return;
        float turn = (lastX == 0 && lastY == 0) ? 0 :
            atan2f(lastX * chordY - lastY * chordX, lastX * chordX + lastY * chordY);
        if (magnitude(turn) > 1.65f || (arc * turn < 0 && magnitude(turn) > .62f)) {
            ClearArc();
            return;
        }
        arc += turn;
        arcLength += length;
        pathX += chordX;
        pathY += chordY;
        lastX = chordX;
        lastY = chordY;
        chordX = chordY = sampleAge = 0;
        if (magnitude(arc) > 5.48f && arcLength > 155 && arcTime > .14f &&
            arcLength > arcTime * 245 && Norm(pathX, pathY) < .22f * arcLength)
            Swoon(arc);
    }
    void Reactions(Point p, float u, float dt, float dx, float dy, float distance, int buttons,
                   bool blocked, bool reset) {
        if (reset || reduced) {
            flap = flapPhase = joy = 0;
            twirlAge = 2;
            releaseTime = -2;
        }
        if (blocked || buttons != 0) {
            dizzy = 0;
            turns = gentle = 0;
            if (blocked || buttons != 1) releaseTime = -2;
        }
        // Confirm on release so a drag can never count as a second tap.
        if (!blocked && previousButtons == 1 && buttons == 0) {
            if (!pulling && clickAge < .32f && Norm(p.X - press.X, p.Y - press.Y) < 6 * u) {
                if (t - releaseTime < .38f && Norm(p.X - released.X, p.Y - released.Y) < 10 * u) {
                    joy = 1.2f;
                    releaseTime = -2;
                } else {
                    releaseTime = t;
                    released = p;
                }
            } else releaseTime = -2;
        }
        if (!blocked && buttons == 0 && dizzy <= 0 && fold < .05f && tap > .45f) Circle(dx, dy, dt);
        else ClearArc();
        if (!Bird) {
            flap = 0;
            return;
        }
        bool free = buttons == 0 ? tap > .39f : buttons == 1 && pulling;
        float air = !blocked && free && dizzy <= 0 && fold < .05f ?
            Smooth(Clamp((distance / dt - 235) / 440, 0, 1)) : 0;
        flap = Ease(flap, air, air > flap ? 15 : 6, dt);
        if (flap < .002f) flap = 0;
        if (flap > 0) flapPhase = fmodf(flapPhase + dt * (14 + 8 * flap), 6.283185f);
    }
    float Walk() const { return walk; }
    float Gallop() const { return gallop; }
    float Flight() const { return flight; }
    float AimX() const { return aimX; }
    float AimY() const { return aimY; }
    float DriftX() const { return driftX; }
    float DriftY() const { return driftY; }
    bool Animating() const {
        return quiet < .85f || walk > .03f || tap < .54f || roll < .78f || dizzy > 0 || joy > 0 || desk > 0 ||
               wake < .65f || twirlAge < 1;
    }
    float RollJump() const { return fold * (.62f - .38f * (float)cos(angle * .017453293f)); }
    float Contact() const {
        float elapsed = clickAge - (both ? .19f : .15f);
        return elapsed > 0 && elapsed < .15f ? Sin(elapsed * 20.944f) * (1 - drag) : 0;
    }
    Point previous, press;
    int paw{};
    bool ready{};
    float desk{}, board{}, yaw{}, neck{}, beat{}, goal{};
    float Keyboard() const { return board; }
    float TypingBeat() const { return beat; }
    float Yaw() const { return yaw; }
    float HeadYaw() const { return neck; }
    float Stroke(int side) { return .5f + .5f * side * Sin(beat); }
    static float Turn(float a, float b, float dt, float k) {
        float delta = (float)atan2(sin(b - a), cos(b - a));
        // When reversing across a horizontal path, prefer the arc facing the viewer.
        float start = (float)atan2(sin(a), cos(a));
        float finish = (float)atan2(sin(b), cos(b));
        if (magnitude(delta) > 2.38f && magnitude(start) < 2.06f && magnitude(finish) < 2.06f)
            delta = finish - start;
        return a + Clamp(delta * (1 - (float)exp(-dt * k)), -12 * dt, 12 * dt);
    }
    float X() const { return x; }
    float Y() const { return y; }
    float Time() const { return t; }
    float Run() const { return run; }
    float Facing() const { return dir; }
    float Tail() const { return tail; }
    float Phase() const { return stride; }
    float Idle() const { return quiet; }
    float Nap() const { return nap; }
    float Held() const { return drag; }
    float Dizzy() const { return dizzy; }
    float Joy() const { return joy; }
    float LookY() const { return lookY; }
    float Landing() const { return impact; }
    float Sit() const { return sit; }
    float Back() const { return up; }
    float Stretch() const { return wake < .65f ? Sin(wake * 4.83f) * (1 - run) : 0; }
    // Transfer weight, lift, strike, keep contact while held, then recover.
    // The two-paw hop takes longer. Use elapsed time, independent of frame rate.
    float TapPhase() const { return tap / (both ? .52f : .42f); }
    bool Both() const { return both; }
    float Plant() const { return (1 - drag) * (1 - Smooth(Clamp((TapPhase() - .78f) / .58f, 0, 1))); }
    float Windup() const {
        float k = TapPhase();
        return k < .2f ? Smooth(k * 5) : k < .4f ? 1 - Smooth((k - .2f) * 5) : 0;
    }
    float Paw() const {
        float k = TapPhase();
        return paw * (k < .24f   ? 0
                      : k < .40f ? Smooth((k - .24f) / .16f)
                      : k < .58f ? 1
                      : k < 1    ? 1 - Smooth((k - .58f) / .42f)
                                 : 0);
    }
    float Strike(int side) { return both ? magnitude(Paw()) : bigger(0, side * Paw()); }
    float Raise(int side) { return both || side == paw ? Windup() : 0; }
    float Spin() const {
        float phase = fmodf(angle, 360);
        if (omega < 0 && phase > 0)
            return phase - 360;
        if (omega > 0 && phase < 0)
            return phase + 360;
        return phase;
    }
    float Curl() const { return fold; }
    float RollYaw() const { return rollYaw; }
    float AngularSpeed() const { return omega; }
    float Blink() const { return bigger(nap, bigger(0, 1 - magnitude(t - blinkAt) * 12)); }
    bool Sleeping() const { return quiet > 7 && nap > .99f; }
    static float Sin(float v) { return (float)sin(v); }
    static float Clamp(float v, float a, float b) { return bigger(a, smaller(b, v)); }
    static float Ease(float a, float b, float k, float dt) { return b + (a - b) * (float)exp(-dt * k); }
    static float Smooth(float a) { return a * a * (3 - 2 * a); }
    static float Norm(float a, float b) { return (float)sqrt(a * a + b * b); }
    static float Mix(float a, float b, float f) { return a + (b - a) * f; }

    // Coalesce high-resolution wheel messages for one animation tick. A
    // reversal immediately replaces forward momentum, with no backlog.
    static int WheelInput(int pending, int raw) {
        if (raw == 0)
            return pending;
        if (sgn(pending) != sgn(raw))
            pending = 0;
        return sgn(raw) * smaller(4, magnitude(pending) + bigger(1, magnitude(raw) / 120));
    }
    void Tumble(int wheel, float dt) {
        const float drive = .18f, land = .46f;
        if (wheel != 0) {
            if (roll >= drive + land)
                rollYaw = yaw;
            int sign = sgn(wheel);
            float strength = smaller(4, magnitude(wheel));
            float extra = roll < drive && sign == rollSign ? bigger(0, pace - 540) * .7f : 0;
            pace = smaller(1160, 545 + strength * 155 + extra);
            rollSign = sign;
            roll = 0;
        }
        if (roll >= drive + land)
            return;
        // Free rotation while the wheel is moving. When it stops, match the
        // incoming angular speed, then ease the last turn to upright exactly.
        int count = (int)ceil(dt * 120);
        float h = dt / count;
        for (int j = 0; j < count; j++) {
            float before = roll;
            roll += h;
            if (before < drive) {
                float step = smaller(h, drive - before);
                omega = Ease(omega, rollSign * pace, 25, step);
                angle += step * omega;
                fold = Ease(fold, 1, 23, step);
                if (roll < drive)
                    continue;
                landFrom = angle;
                landSpeed = omega;
                upright = rollSign * 360 * (float)ceil((rollSign * angle + magnitude(omega) * .15f) / 360);
            }
            float q = Clamp((roll - drive) / land, 0, 1), k = 1 - q;
            angle = Mix(landFrom, upright, Smooth(q)) + landSpeed * land * q * k * k;
            omega = 6 * q * k * (upright - landFrom) / land + landSpeed * k * (1 - 3 * q);
            fold = 1 - Smooth(Clamp((q - .54f) / .46f, 0, 1));
            if (q >= 1) {
                angle = omega = fold = 0;
                roll = 9;
                impact = bigger(impact, .48f);
                break;
            }
        }
    }

    // Use a free side of the menu. Follow its row, not its text column.
    void AlongMenu(Rectangle menu, Point p, Rectangle area, float margin, float u) {
        if (menu != oldMenu) {
            float left = menu.Left - area.Left, right = area.Right() - menu.Right();
            bool byLeft = p.X <= menu.Left + menu.Width * .5f;
            if (left >= margin * 2 || right >= margin * 2)
                rail = left >= margin * 2 && (byLeft || right < margin * 2) ? -1 : 1;
            else
                rail = menu.Top - area.Top > area.Bottom() - menu.Bottom() ? -2 : 2;
        }
        if (magnitude(rail) == 1) {
            targetX = (rail < 0 ? menu.Left : menu.Right()) + rail * margin;
            targetY = Clamp(p.Y, menu.Top, menu.Bottom()) - 9 * u;
        } else {
            targetX = Clamp(p.X, menu.Left, menu.Right());
            targetY = (rail < 0 ? menu.Top : menu.Bottom()) + rail * margin * .5f;
        }
    }

    // Acceleration and braking are distance based. Near the cursor a dead zone lets
    // the pet watch fine pointer corrections without shuffling over the work.
    void Chase(float tx, float ty, float u, float dt, bool urgent) {
        float beforeX = x, beforeY = y;
        int frames = bigger(1, (int)ceil(dt * 120));
        float step = dt / frames;
        for (int i = 0; i < frames; i++) {
            float dx = (tx - x) / u, dy = (ty - y) / u, dist = Norm(dx, dy);
            float v = smaller(dist * (urgent ? 23 : 12),
                              smaller(urgent ? 900 + dist * 5 : 290 + bigger(0, dist - 118) * 4.6f,
                                      (float)sqrt(2 * (urgent ? 11500 : 2650) * dist) + dist * 3));
            float scale = v / bigger(.01f, dist);
            float k = urgent ? 32 : dist < 42 ? 27 : 17;
            vx = Ease(vx, dx * scale, k, step);
            vy = Ease(vy, dy * scale, k, step);
            x += vx * step * u;
            y += vy * step * u;
        }
        float dx1 = (x - beforeX) / u, dy1 = (y - beforeY) / u;
        travelSpeed = Norm(dx1, dy1) / dt;
        float moving = Smooth(Clamp(travelSpeed / 34, 0, 1));
        walk = Ease(walk, moving, 20, dt);
        gallop = Ease(gallop, Smooth(Clamp((travelSpeed - 96) / 143, 0, 1)), 13, dt);
        flight = Ease(flight, Smooth(Clamp((travelSpeed - 335) / 400, 0, 1)), 12, dt);
        // A planted foot moves backwards exactly as far as the body moves forward.
        // Above sprint speed lengthen the airborne phase instead of spinning the feet.
        float cycle = Mix(44, 100, gallop);
        stride = fmodf(stride + smaller(21, travelSpeed * 6.283185f / cycle) * dt, 6.283185f);
        driftX = Ease(driftX, Clamp(vx / 274, -1, 1), 9, dt);
        driftY = Ease(driftY, Clamp(vy / 274, -1, 1), 9, dt);
    }
    void Step(Point p, Rectangle area, float u, float dt, int buttons, int wheel, bool typing = false,
              Rectangle menu = {}) {
        dt = Clamp(dt, .001f, .24f);
        t += dt;
        tap += dt;
        clickAge += dt;
        float dx = (p.X - previous.X) / u, dy = (p.Y - previous.Y) / u;
        float distance = (float)sqrt(dx * dx + dy * dy);
        bool reset = !ready || !area.IntersectsWith(monitor);
        monitor = area;
        if (reset) {
            distance = dx = dy = 0;
            ready = true;
            vx = vy = 0;
            dir = tail = 0;
            turns = gentle = 0;
            sx = sy = fastUntil = 0;
        }
        bool moved = distance > .2f;
        int down = buttons & ~previousButtons;
        pounceAge += dt;
        twirlAge += dt;
        if (!reduced && moved && quiet > .78f && quiet < 5.4f && !typing && buttons == 0 && distance > 1)
            pounceAge = 0;
        if (typing || down != 0 || wheel != 0)
            pounceAge = 1;
        if (reduced) {
            twirlAge = 2;
            pounceAge = 1;
            angle = omega = fold = joy = dizzy = 0;
            roll = 9;
        }
        quiet = moved || typing || desk > .001f || buttons != 0 || wheel != 0 || reset ||
                        previousButtons != buttons
                    ? 0
                    : quiet + dt;
        float peek = quiet > .62f && quiet < 2.1f ? Sin((quiet - .62f) * 2.12f) : 0;
        curious = Ease(curious, peek, 11, dt);
        if (down != 0) {
            tap = clickAge = 0;
            press = p;
            paw = (down & 2) != 0 ? -1 : 1;
            both = (down & 4) != 0 || (buttons & 3) == 3;
            headingX = ready && !reset ? Clamp((p.X - x) / bigger(1, Norm(p.X - x, p.Y - y)), -1, 1) : 0;
            if (Bird && !both && paw > 0) {
                // Stay on the same side of the pointer during drag reversals.
                headingX = p.X - area.Left < 84 * u ? -1 : area.Right() - p.X < 84 * u ? 1 :
                    magnitude(headingX) > .22f ? (headingX > 0 ? 1 : -1) : dir < -.2f ? -1 : 1;
            }
            feedX = feedY = 0;
        }
        if (buttons != 0 && down == 0)
            tap = smaller(tap, both ? .23f : .184f);
        // A new press takes priority over the remaining coast of a scroll.
        if ((typing || buttons != 0 || (roll >= 9 && wheel == 0)) && fold > 0) {
            roll = 9;
            angle = Ease(angle, (float)round(angle / 360) * 360, 35, dt);
            omega = 0;
            fold = Ease(fold, 0, 36, dt);
            if (fold < .01f)
                angle = fold = 0;
        } else
            Tumble(typing || buttons != 0 || reduced ? 0 : wheel, dt);
        wake += dt;
        if (quiet == 0 && nap > .75f)
            wake = 0;
        if (t > blinkAt + .11f)
            blinkAt = t + 2.6f + 1.15f * Sin(t * 1.72f);
        dizzy = bigger(0, dizzy - dt);
        joy = bigger(0, joy - dt);
        bool blocked = typing || wheel != 0 || !menu.IsEmpty() || reset || reduced;
        Reactions(p, u, dt, dx, dy, distance, buttons, blocked, reset);
        if (moved) {
            float speed = distance / dt;
            if (distance >= 1) {
                // At a smooth turning point the instantaneous velocity is almost zero.
                // Use the short approach, not just the first sample in the new direction.
                if (speed > 530)
                    fastUntil = t + .085f;
                bool reverse = (dx * sx + dy * sy) < -.55f * distance;
                if (!blocked && reverse && dizzy <= 0 && buttons == 0) {
                    if (t <= fastUntil) {
                        turns = t - turnAt < .32f ? turns + 1 : 1;
                        turnAt = t;
                        if (turns >= 4) Swoon(dx);
                    } else if (speed > 35 && buttons == 0) {
                        gentle = t - strokeAt < .5f ? gentle + 1 : 1;
                        strokeAt = t;
                        if (gentle >= 3) {
                            if (joy == 0 && twirlAge > 1) {
                                joy = 1.2f;
                                twirlAge = 0;
                                twirlSign = dx < 0 ? -1 : 1;
                            }
                            gentle = 0;
                        }
                    }
                }
                sx = dx / distance;
                sy = dy / distance;
            }
        }
        pulling = (buttons & 1) != 0 && ((pulling && !reset && (down & 1) == 0) ||
                                         magnitude(p.X - press.X) + magnitude(p.Y - press.Y) > 6 * u);
        drag = Ease(drag, pulling ? 1 : 0, 18, dt);
        if (pulling && moved && !Bird)
            headingX = Ease(headingX, dx / bigger(.01f, distance), 14, dt);
        feedX = Ease(feedX, pulling ? Clamp(dx / dt, -760, 760) : 0, 34, dt);
        feedY = Ease(feedY, pulling ? Clamp(dy / dt, -760, 760) : 0, 34, dt);
        sit = Ease(sit, quiet > 1.3f ? 1 : 0, quiet > 1.3f ? 5 : 21, dt);
        nap = Ease(nap, quiet > 5.4f ? 1 : 0, quiet > 5.4f ? 3.5f : 19, dt);
        float radius = smaller(49 * u, smaller(area.Width, area.Height) * .5f);
        if (reset) {
            x = targetX = Clamp(p.X, area.Left + radius, area.Right() - radius);
            y = targetY = Clamp(p.Y + (p.Y - area.Top < 77 * u ? 58 : -60) * u, area.Top + radius,
                                area.Bottom() - radius);
        }
        float rx = (p.X - x) / u, ry = (p.Y - y) / u, range = Norm(rx, ry);
        float approach = both ? .4f : .32f;
        bool swat = tap < approach || buttons != 0;
        if (!moved && quiet > .14f)
            following = false;
        if (!menu.IsEmpty())
            AlongMenu(menu, p, area, radius + 4 * u, u);
        else if (desk > 0 || typing) {
            targetX = area.Right() - radius;
            targetY = area.Bottom() - radius;
        } else if (dizzy > 0) {
            targetX = x; targetY = y; following = false;
        } else if (swat) {
            // Approach the contact with the whole body. A fast drag can outrun
            // the paws, never the other way around. Keep the pointer below the chin.
            float forward = headingX, along = 28 * forward, above = 30 - 12 * magnitude(forward);
            if (Bird && !both) {
                along = paw > 0 ? (29 - 2 * drag) * forward : -12;
                above = paw > 0 ? 28 - 18 * drag : 21;
            }
            if (p.Y - area.Top < radius + above * u && magnitude(forward) < .65f)
                along = p.X - area.Left < area.Width * .5f ? -32 : 32;
            float lead = bigger(0, 1.0f / 23 - dt * .5f);
            targetX = p.X + (feedX * lead - along) * u;
            targetY = p.Y + (feedY * lead - above) * u;
            following = false;
        } else if (tap - dt < approach) {
            // Release the object, then step out of the way without another mouse move.
            targetX = p.X - headingX * 51 * u;
            targetY = p.Y + (p.Y - area.Top < radius + 46 * u ? 1 : -1) * (60 - 23 * magnitude(headingX)) * u;
        } else if (down != 0 || !oldMenu.IsEmpty() || settle > 0 || moved || range > 76) {
            float gap = 64;
            if (settle > 0 || !oldMenu.IsEmpty()) {
                gap = 60;
                rx = 0;
                ry = 60;
                range = 60;
            }
            if (range > 73)
                following = true;
            if (range > 73 || range < 41 || settle > 0 || !oldMenu.IsEmpty() || (following && range > gap)) {
                if (range < 1) {
                    rx = 0;
                    ry = 1;
                    range = 1;
                }
                float px = p.X - rx * gap / range * u, py = p.Y - ry * gap / range * u;
                if (Norm(p.X - Clamp(px, area.Left + radius, area.Right() - radius),
                         p.Y - Clamp(py, area.Top + radius, area.Bottom() - radius)) < 38 * u) {
                    px = p.X + (p.X < area.Left + area.Width * .5f ? gap : -gap) * u;
                    py = p.Y;
                }
                targetX = px;
                targetY = py;
            }
        }
        oldMenu = menu;
        targetX = Clamp(targetX, area.Left + radius, area.Right() - radius);
        targetY = Clamp(targetY, area.Top + radius, area.Bottom() - radius);
        if (!typing && desk > 0) {
            desk = 0;
            settle = .32f;
        }
        settle = bigger(0, settle - dt);
        if (typing)
            desk = 1;
        Chase(targetX, targetY, u, dt, swat || typing || settle > 0);
        // Anchor the torso during bill contact, including drag reversals.
        if (Bird && swat && !both && paw > 0 && !typing && menu.IsEmpty()) {
            float lockToTip = bigger(0, Paw());
            x = Mix(x, p.X - (29 - 2 * drag) * BillSide() * u, lockToTip);
            y = Mix(y, p.Y - (28 - 18 * drag) * u, lockToTip);
        }
        x = Clamp(x, area.Left + radius, area.Right() - radius);
        y = Clamp(y, area.Top + radius, area.Bottom() - radius);
        bool seated = typing && Norm(x - targetX, y - targetY) < 8 * u;
        board = Ease(board, seated ? 1 : 0, seated ? 13 : 25, dt);
        if (board < .001f)
            board = 0;
        beat += dt * (20 + 4 * Sin(t * 5.3f) + 2 * Sin(t * 11.3f));
        push = Ease(push, Clamp((travelSpeed - oldSpeed) / dt / 2150, -1, 1), 12, dt);
        if (oldSpeed > 115 && travelSpeed <= 115 && run > .36f)
            impact += .68f * (1 - impact);
        oldSpeed = travelSpeed;
        impact *= (float)exp(-dt * 8);
        run = Ease(run, smaller(1, travelSpeed / 260), 15, dt);
        float ax = (p.X - x) / u, ay = (p.Y - y) / u;
        float mag = bigger(1, Norm(ax, ay) / 58);
        aimX = Ease(aimX, ax / mag, swat ? 40 : 21, dt);
        aimY = Ease(aimY, ay / mag, swat ? 40 : 21, dt);
        if (Bird && swat && !both && paw > 0) {
            aimX = ax / mag;
            aimY = ay / mag;
        }
        if (dizzy > 0 || (typing && seated))
            goal = 0;
        else if (Bird && swat && !both && paw > 0)
            goal = BillSide() * 1.42f;
        else if (quiet > .72f)
            goal = quiet > 1.5f ? 0 : Clamp(ax / 80, -.68f, .68f);
        else if (swat)
            goal = (float)atan2(ax, bigger(7, ay * .53f));
        else if (!moved && tap < .72f)
            goal = (float)atan2(ax, bigger(7, ay));
        else if (travelSpeed < 16 && quiet < .65f)
            goal = (float)atan2(ax, bigger(-12, ay));
        else if (travelSpeed >= 16)
            goal = (float)atan2(vx, vy);
        neck = Turn(neck, goal, dt, swat ? 24 : 16);
        float before = yaw;
        yaw = Turn(yaw, neck, dt, swat ? 19 : 11);
        steer = Ease(steer, Clamp((yaw - before) / dt / 10, -1, 1), 13, dt);
        up = Ease(up, Clamp(-ay / 55, 0, 1), 11, dt);
        float target = Clamp(ax / 36, -1, 1);
        dir = Ease(dir, quiet > .85f ? 0 : target, 15, dt);
        tail = Ease(tail, dir, 5, dt);
        lookY = Ease(lookY, Clamp(ay / 54, -1, 1), 14, dt);
        previous = p;
        previousButtons = buttons;
    }
};
} // namespace companion
