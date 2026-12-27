#include "CursorBridge.h"
#include "PetRig.hpp"
#include <new>
#include <stdlib.h>
#include <string.h>

namespace {
// Core Graphics receives the actual curves at the destination pixel density.
// No animation atlas, WebView, or full-screen backing store.
struct Quartz {
    CGContextRef ctx = nullptr;
    CGMutablePathRef path = nullptr;
    ~Quartz() {
        if (path)
            CGPathRelease(path);
        if (ctx)
            CGContextRelease(ctx);
    }
    void save() { CGContextSaveGState(ctx); }
    void restore() { CGContextRestoreGState(ctx); }
    void translate(float x, float y) { CGContextTranslateCTM(ctx, x, y); }
    void rotate(float deg) { CGContextRotateCTM(ctx, deg * 0.01745329252); }
    void scale(float x, float y) { CGContextScaleCTM(ctx, x, y); }
    void begin(float x, float y) {
        if (path)
            CGPathRelease(path);
        path = CGPathCreateMutable();
        CGPathMoveToPoint(path, nullptr, x, y);
    }
    void line(float x, float y) { CGPathAddLineToPoint(path, nullptr, x, y); }
    void cubic(float x, float y, float a, float b, float u, float v) {
        CGPathAddCurveToPoint(path, nullptr, x, y, a, b, u, v);
    }
    void color(int c, float alpha = 1) {
        CGContextSetRGBFillColor(ctx, ((c >> 16) & 255) / 255., ((c >> 8) & 255) / 255., (c & 255) / 255.,
                                 alpha);
    }
    void clip() {
        CGContextAddPath(ctx, path);
        CGContextClip(ctx);
    }
    void fill(int c) {
        CGPathCloseSubpath(path);
        color(c);
        CGContextAddPath(ctx, path);
        CGContextFillPath(ctx);
    }
    void stroke(int c, float width) {
        CGContextSetRGBStrokeColor(ctx, ((c >> 16) & 255) / 255., ((c >> 8) & 255) / 255., (c & 255) / 255.,
                                   1);
        CGContextSetLineWidth(ctx, width);
        CGContextAddPath(ctx, path);
        CGContextStrokePath(ctx);
    }
    void dot(int c, float x, float y, float w, float h, float alpha = 1) {
        color(c, alpha);
        CGContextFillEllipseInRect(ctx, CGRectMake(x - w, y - h, w * 2, h * 2));
    }
    void rect(int c, float x, float y, float w, float h) {
        color(c);
        CGContextFillRect(ctx, CGRectMake(x, y, w, h));
    }
    void effects(const companion::CursorMotion &m, int kind) {
        float t = m.Time();
        if (m.Dizzy() > 0) {
            float size = m.Stars();
            for (int i = 0; i < 3 && size > 0; ++i) {
                float a = (2.1f - m.Dizzy()) * 6.8f + i * 2.0944f;
                float x = (kind == 2 ? 0 : m.FallSide() * 22) + cosf(a) * 17;
                float y = (kind == 2 ? -48 : -26) + sinf(a) * 4, r = (5.3f + sinf(a)) * size;
                if (r < .1f) continue;
                begin(x + r * cosf(a * .6f), y + r * sinf(a * .6f));
                for (int j = 1; j <= 10; ++j) {
                    float angle = a * .6f + j * .62831853f, k = (j % 2 ? .49f : 1) * r;
                    line(x + k * cosf(angle), y + k * sinf(angle));
                }
                fill(0xffbf22);
                dot(0xfff1d8, x - .1f * r, y - .12f * r, r * .29f, r * .29f);
            }
        } else if (m.Joy() > 0) {
            for (int j = 0; j < 3; ++j) {
                float z = (1.2f - m.Joy() - j * .14f) / .92f;
                if (z <= 0 || z >= 1) continue;
                float pulse = sinf(z * 3.141593f), r = (j == 1 ? 7 : 5) * (.5f + .5f * pulse);
                save();
                translate((j - 1) * (12 + z * 20) + 3 * sinf(z * 6 + j), -21 - z * 38);
                scale(r, r);
                CGContextSetAlpha(ctx, fminf(1, 2 * pulse));
                begin(0, 1);
                cubic(-2, -.22f, -.64f, -1.6f, 0, -.59f);
                cubic(.64f, -1.6f, 2, -.22f, 0, 1);
                fill(0xff517a);
                restore();
            }
        } else if (m.Nap() > .7f) {
            float a = fmodf(t * .63f, 1), y = -12 - 24 * a;
            save();
            CGContextSetAlpha(ctx, sinf(3.14f * a));
            begin(21, y);
            line(28, y);
            line(21, y + 7);
            line(28, y + 7);
            stroke(0x8e88ff, 2);
            restore();
        } else if (m.Contact() > 0 && m.Keyboard() < .05f) {
            float k = fminf(1, 49 / sqrtf(m.AimX() * m.AimX() + m.AimY() * m.AimY() + 1));
            float x = m.AimX() * k, y = m.AimY() * k, d = 7 + 4 * m.Contact();
            save();
            CGContextSetAlpha(ctx, m.Contact() * .9f);
            for (int i = 0; i < 6; i++) {
                float a = i * 1.0472f + .22f, dx = cosf(a), dy = sinf(a);
                begin(x + 7 * dx, y + 7 * dy);
                line(x + d * dx, y + d * dy);
                stroke(0xffbd42, 1.6f);
            }
            restore();
        }
    }
};
companion::Rectangle localRect(CGRect r) {
    return {float(r.origin.x), float(r.origin.y), float(r.size.width), float(r.size.height)};
}
} // namespace

struct DAActor {
    companion::CursorMotion motion;
    Quartz canvas;
    companion::PetRig<Quartz> rig{canvas, motion};
    int size = 0, pad = 0, count = 0;
    struct Sample {
        int offset, loss;
    };
    Sample samples[289]{};
    uint8_t *matte = nullptr;
    ~DAActor() { free(matte); }
    bool prepare(int n, float scale) {
        if (n == size)
            return true;
        if (n < 48 || n > 512)
            return false;
        auto space = CGColorSpaceCreateDeviceRGB();
        auto bitmap = CGBitmapContextCreate(nullptr, n, n, 8, n * 4, space,
                                            static_cast<uint32_t>(kCGImageAlphaPremultipliedFirst) |
                                                static_cast<uint32_t>(kCGBitmapByteOrder32Little));
        CGColorSpaceRelease(space);
        if (!bitmap)
            return false;
        uint8_t *mask = static_cast<uint8_t *>(calloc(n, n));
        if (!mask) {
            CGContextRelease(bitmap);
            return false;
        }
        if (canvas.ctx)
            CGContextRelease(canvas.ctx);
        free(matte);
        matte = mask;
        canvas.ctx = bitmap;
        size = n;
        CGContextSetLineCap(bitmap, kCGLineCapRound);
        CGContextSetLineJoin(bitmap, kCGLineJoinRound);
        float radius = fmaxf(1, scale * 1.75f);
        pad = int(ceilf(radius + .5f));
        count = 0;
        for (int j = -pad; j <= pad; j++)
            for (int i = -pad; i <= pad; i++) {
                float loss = sqrtf(i * i + j * j) - radius;
                if (loss < 1)
                    samples[count++] = {j * n + i, int(255 * fmaxf(0, loss))};
            }
        return true;
    }
    void outline() {
        // Work only on silhouette edges. The native premultiplied BGRA layout and
        // fixed n*4 stride are chosen explicitly when preparing the context.
        CGContextFlush(canvas.ctx);
        auto *pixels = static_cast<uint8_t *>(CGBitmapContextGetData(canvas.ctx));
        const int n = size;
        memset(matte, 0, n * n);
        for (int y = pad; y < n - pad; y++)
            for (int x = pad; x < n - pad; x++) {
                int pos = y * n + x;
                auto *p = pixels + 4 * pos + 3;
                int a = *p;
                if (!a || (a == 255 && p[-4] == 255 && p[4] == 255 && p[-4 * n] == 255 && p[4 * n] == 255))
                    continue;
                for (int j = 0; j < count; j++) {
                    auto &v = matte[pos + samples[j].offset];
                    int value = a - samples[j].loss;
                    if (value > v)
                        v = static_cast<uint8_t>(value);
                }
            }
        for (int i = 0; i < n * n; i++) {
            if (!matte[i])
                continue;
            auto *p = pixels + i * 4;
            int f = (255 - p[3]) * matte[i] / 255;
            for (int channel = 0; channel < 4; channel++)
                p[channel] += f;
        }
    }
};
DAActor *DAActorCreate() { return new (std::nothrow) DAActor{}; }
void DAActorDestroy(DAActor *a) { delete a; }
DAPose DAAdvance(DAActor *a, CGPoint p, CGRect bounds, CGRect menu, float unit, float dt, int32_t buttons,
                 int32_t wheel, bool typing, bool reduced, bool bird) {
    auto &m = a->motion;
    m.reduced = reduced;
    m.Bird = bird;
    m.Step({float(p.x), float(p.y)}, localRect(bounds), unit, dt, buttons, wheel, typing, localRect(menu));
    return {m.X(), m.Y(), m.Idle(), m.Held(), m.Curl(), m.Paw(), m.Keyboard(), m.Animating(), m.Sleeping()};
}
CGImageRef DAImage(DAActor *a, int32_t kind, float scale, bool effects, bool bones) {
    if (kind < 0 || kind > 6 || !isfinite(scale) || scale < .4f || scale > 3.4f)
        return nullptr;
    int n = int(ceilf(148 * scale));
    if (!a->prepare(n, scale))
        return nullptr;
    Quartz &q = a->canvas;
    CGContextClearRect(q.ctx, CGRectMake(0, 0, n, n));
    q.save();
    q.translate(n * .5f, n * .5f);
    q.scale(scale, -scale);
    a->rig.Paint(kind, bones);
    if (effects && !a->motion.reduced)
        q.effects(a->motion, kind);
    a->outline();
    CGContextSetBlendMode(q.ctx, kCGBlendModeDestinationOver);
    float shadow = 1 - .45f * a->motion.RollJump() - .28f * a->motion.Flight() - .045f * a->motion.Hop();
    q.dot(0x1d1432, 0, 28, (20 + 4 * a->motion.Walk() + 14 * a->motion.Faint()) * shadow, 3, .14f * shadow);
    q.restore();
    return CGBitmapContextCreateImage(q.ctx);
}
