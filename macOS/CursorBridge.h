#pragma once
#include <CoreGraphics/CoreGraphics.h>
#include <stdbool.h>
#include <stdint.h>
#ifdef __cplusplus
extern "C" {
#endif
typedef struct DAKitten DAKitten;
typedef struct {
    double x,speed,face,look,up,wall,sleep,tap,side,air,kick,load,wash,game,edge,top,hang,haul,step,pitch,gain;
} DAClimb;
DAKitten *_Nullable DAKittenCreate(void);
void DAKittenDestroy(DAKitten *_Nonnull cat);
CGImageRef _Nullable DAKittenFrame(DAKitten *_Nonnull cat,DAClimb pose,double dt,int32_t pixels) CF_RETURNS_RETAINED;

typedef struct DAActor DAActor;
typedef struct {
    float x, y, idle, grip, curl, hit, keyboard;
    bool active, sleeping;
} DAPose;

DAActor *_Nullable DAActorCreate(void);
void DAActorDestroy(DAActor *_Nonnull actor);
DAPose DAAdvance(DAActor *_Nonnull actor, CGPoint cursor, CGRect area, CGRect menu, float unit, float seconds,
                 int32_t buttons, int32_t scroll, bool typing, bool reduced, bool bird);
CGImageRef _Nullable DAImage(DAActor *_Nonnull actor, int32_t kind, float pixelsPerUnit, bool effects,
                             bool bones) CF_RETURNS_RETAINED;
#ifdef __cplusplus
}
#endif
