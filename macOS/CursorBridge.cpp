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
    void effects(const companion::CursorMotion &m) {
        float t = m.Time();
        if (m.Dizzy() > 0) {
            for (int i = 0; i < 3; ++i) {
                float a = t * 7 + i * 2.0944f, x = cosf(a) * 20, y = -33 + sinf(a) * 6,
                      r = 4 * fminf(1, m.Dizzy() * 3);
                begin(x - r, y);
                line(x + r, y);
                stroke(0xffbc2b, 2);
                begin(x, y - r);
                line(x, y + r);
                stroke(0xffbc2b, 2);
            }
        } else if (m.Joy() > 0) {
            float k = 1 - m.Joy() / 1.2f, x = 23 + 4 * sinf(7 * t), y = -20 - k * 21;
            save();
            CGContextSetAlpha(ctx, sinf(3.14f * k));
            begin(x, y + 6);
            cubic(x - 13, y - 1, x - 4, y - 10, x, y - 3);
            cubic(x + 4, y - 10, x + 13, y - 1, x, y + 6);
            fill(0xff517a);
            restore();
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
                 int32_t wheel, bool typing, bool reduced) {
    auto &m = a->motion;
    m.reduced = reduced;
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
        q.effects(a->motion);
    a->outline();
    CGContextSetBlendMode(q.ctx, kCGBlendModeDestinationOver);
    float shadow = 1 - .45f * a->motion.RollJump() - .28f * a->motion.Flight();
    q.dot(0x1d1432, 0, 28, (20 + 4 * a->motion.Walk()) * shadow, 3, .14f * shadow);
    q.restore();
    return CGBitmapContextCreateImage(q.ctx);
}
