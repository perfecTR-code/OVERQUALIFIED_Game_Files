using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pause menu hover-bar 2D execution silhouette animator.
/// Uses Blender-rendered pure-black arm+weapon silhouettes and a tactical soldier silhouette
/// with code-drawn black bullet capsule, crisp white tracer tail, muzzle flash, casings,
/// dark blood droplets, and backward collapse. One-shot playback per hover enter (no looping).
/// </summary>
internal sealed class PauseHoverExecutionAnim
{
    private const int SlotCount = 5;
    private const float FloorPadding = 2f;
    private const float MaxFallAngleDeg = 86f;

    private enum WeaponKind
    {
        Pistol = 0,
        Rifle = 1,
        Shotgun = 2
    }

    private struct ShotDef
    {
        public float fireAt;
        public bool fired;
        public bool isFinal;
    }

    private struct Bullet
    {
        public float x;
        public float y;
        public float vx;
        public float vy;
        public float trailLen;
        public float size;
        public bool exited;
        public bool isFinal;
    }

    private struct BloodDrop
    {
        public float x;
        public float y;
        public float vx;
        public float vy;
        public float radius;
        public float life;
        public float maxLife;
        public Color color;
    }

    private struct FloorSplat
    {
        public float x;
        public float w;
        public float h;
        public Color color;
    }

    private struct Casing
    {
        public float x;
        public float y;
        public float vx;
        public float vy;
        public float rotDeg;
        public float vrotDeg;
        public float life;
    }

    private sealed class SlotState
    {
        public bool started;
        public float time;
        public float lastStageWidth = 200f;
        public float lastBarHeight = 44f;
        public WeaponKind weapon;
        public int shotCount;
        public int pelletCount;
        public float recoil;
        public float muzzleFlash;
        public float hitStop;
        public float stagger;
        public bool fallStarted;
        public float fallAngleDeg;
        public float fallVelDeg;
        public float fallX;
        public readonly List<ShotDef> shots = new List<ShotDef>(2);
        public readonly List<Bullet> bullets = new List<Bullet>(6);
        public readonly List<BloodDrop> blood = new List<BloodDrop>(32);
        public readonly List<FloorSplat> splats = new List<FloorSplat>(36);
        public readonly List<Casing> casings = new List<Casing>(4);
    }

    private readonly SlotState[] _slots = new SlotState[SlotCount];
    private readonly System.Random _rng = new System.Random();

    private bool _resourcesLoaded;
    private Texture2D _pistolTex;
    private Texture2D _rifleTex;
    private Texture2D _shotgunTex;
    private Texture2D _soldierTex;

    private Texture2D _bulletTex;
    private Texture2D _tracerTex;
    private Texture2D _muzzleTex;
    private Texture2D _dotTex;
    private Texture2D _pixelTex;

    public PauseHoverExecutionAnim()
    {
        for (int i = 0; i < SlotCount; i++)
        {
            _slots[i] = new SlotState();
            ConfigureSlotWeapon(i, _slots[i]);
        }
    }

    private static void ConfigureSlotWeapon(int navIndex, SlotState s)
    {
        // NavLabels bottom-up order:
        // 4: RESUME, 3: SETTINGS, 2: GORE TEST ARENA, 1: RESTART LEVEL, 0: QUIT GAME
        switch (navIndex)
        {
            case 4:
                s.weapon = WeaponKind.Pistol;
                s.shotCount = 1;
                s.pelletCount = 1;
                break;
            case 3:
                s.weapon = WeaponKind.Rifle;
                s.shotCount = 2;
                s.pelletCount = 1;
                break;
            case 2:
                s.weapon = WeaponKind.Shotgun;
                s.shotCount = 1;
                s.pelletCount = 4;
                break;
            case 1:
                s.weapon = WeaponKind.Rifle;
                s.shotCount = 1;
                s.pelletCount = 1;
                break;
            default:
                s.weapon = WeaponKind.Shotgun;
                s.shotCount = 1;
                s.pelletCount = 5;
                break;
        }
    }

    private void EnsureResources()
    {
        if (_resourcesLoaded) return;
        _resourcesLoaded = true;

        _pistolTex = Resources.Load<Texture2D>("UI/PauseHover/arm_pistol");
        _rifleTex = Resources.Load<Texture2D>("UI/PauseHover/arm_rifle");
        _shotgunTex = Resources.Load<Texture2D>("UI/PauseHover/arm_shotgun");
        _soldierTex = Resources.Load<Texture2D>("UI/PauseHover/soldier_tactical");

        _bulletTex = MakeBulletCapsuleTex(32, 16);
        _tracerTex = MakeTracerGradientTex(64, 4);
        _muzzleTex = MakeMuzzleFlashTex(32, 32);
        _dotTex = MakeCircleTex(16);
        _pixelTex = MakeSolidPixelTex(Color.white);
    }

    public void TriggerForSlot(int navIndex)
    {
        if (navIndex < 0 || navIndex >= SlotCount || navIndex == 2) return;
        SlotState s = _slots[navIndex];
        ConfigureSlotWeapon(navIndex, s);

        s.started = true;
        s.time = 0f;
        s.recoil = 0f;
        s.muzzleFlash = 0f;
        s.hitStop = 0f;
        s.stagger = 0f;
        s.fallStarted = false;
        s.fallAngleDeg = 0f;
        s.fallVelDeg = 0f;
        s.fallX = 0f;

        s.shots.Clear();
        s.bullets.Clear();
        s.blood.Clear();
        s.splats.Clear();
        s.casings.Clear();

        for (int i = 0; i < s.shotCount; i++)
        {
            s.shots.Add(new ShotDef
            {
                // Brief delay lets the crimson hover rectangle & silhouettes fade in cleanly before firing
                fireAt = 0.22f + (i * 0.34f),
                fired = false,
                isFinal = (i == s.shotCount - 1)
            });
        }
    }

    public void ResetAll()
    {
        for (int i = 0; i < SlotCount; i++)
        {
            SlotState s = _slots[i];
            s.started = false;
            s.time = 0f;
            s.recoil = 0f;
            s.muzzleFlash = 0f;
            s.hitStop = 0f;
            s.stagger = 0f;
            s.fallStarted = false;
            s.fallAngleDeg = 0f;
            s.fallVelDeg = 0f;
            s.fallX = 0f;
            s.shots.Clear();
            s.bullets.Clear();
            s.blood.Clear();
            s.splats.Clear();
            s.casings.Clear();
        }
    }

    public void Update(float udt)
    {
        float dt = Mathf.Clamp(udt, 0f, 0.05f);
        if (dt <= 0f) return;

        for (int i = 0; i < SlotCount; i++)
        {
            SlotState s = _slots[i];
            if (!s.started) continue;

            if (s.hitStop > 0f)
            {
                s.hitStop = Mathf.Max(0f, s.hitStop - dt);
                continue;
            }

            s.time += dt;
            ComputeWeaponLayout(s.weapon, s.lastStageWidth, s.lastBarHeight, out float wx, out float wy, out float ww, out float wh, out float mx, out float my, out _, out _, out _);
            float soldierCenterX = s.lastStageWidth - 34f;

            // Fire scheduled shots
            for (int si = 0; si < s.shots.Count; si++)
            {
                ShotDef shot = s.shots[si];
                if (!shot.fired && s.time >= shot.fireAt)
                {
                    shot.fired = true;
                    s.shots[si] = shot;
                    s.recoil = 1f;
                    s.muzzleFlash = 1f;

                    float breechOffset = s.weapon == WeaponKind.Pistol ? 16f : 28f;
                    s.casings.Add(new Casing
                    {
                        x = mx - breechOffset,
                        y = my - 1f,
                        vx = -(18f + RandRange(0f, 22f)),
                        vy = -(64f + RandRange(0f, 30f)),
                        rotDeg = RandRange(0f, 360f),
                        vrotDeg = 680f + RandRange(0f, 520f),
                        life = 0f
                    });

                    int pellets = Mathf.Max(1, s.pelletCount);
                    for (int p = 0; p < pellets; p++)
                    {
                        float fan = pellets > 1 ? (((p / (float)(pellets - 1)) - 0.5f) * 0.13f) : 0f;
                        float spd = s.weapon == WeaponKind.Shotgun
                            ? 245f + RandRange(0f, 30f)
                            : (s.weapon == WeaponKind.Rifle ? 280f : 215f);
                        s.bullets.Add(new Bullet
                        {
                            x = mx,
                            y = my + (pellets > 1 ? (p - (pellets - 1) * 0.5f) * 1.1f : 0f),
                            vx = Mathf.Cos(fan) * spd,
                            vy = Mathf.Sin(fan) * spd,
                            trailLen = s.weapon == WeaponKind.Shotgun ? 24f : 38f,
                            size = s.weapon == WeaponKind.Pistol ? 3.2f : (s.weapon == WeaponKind.Shotgun ? 2.1f : 2.8f),
                            exited = false,
                            isFinal = shot.isFinal
                        });
                    }
                }
            }

            s.recoil = Mathf.Max(0f, s.recoil - dt * 4.8f);
            s.muzzleFlash = Mathf.Max(0f, s.muzzleFlash - dt * 12.0f);
            s.stagger = Mathf.Max(0f, s.stagger - dt * 3.6f);

            // Step bullets
            for (int bi = s.bullets.Count - 1; bi >= 0; bi--)
            {
                Bullet b = s.bullets[bi];
                b.x += b.vx * dt;
                b.y += b.vy * dt;

                if (!b.exited && b.x >= soldierCenterX - 4f)
                {
                    b.exited = true;
                    b.vx *= 0.88f;
                    int dropCount = s.weapon == WeaponKind.Shotgun ? 11 : 22;
                    float spdScale = s.weapon == WeaponKind.Shotgun ? 1.15f : 1.0f;
                    SpawnBlood(s, soldierCenterX + 4f, b.y, dropCount, spdScale, s.weapon == WeaponKind.Shotgun);

                    if (b.isFinal)
                    {
                        if (!s.fallStarted)
                        {
                            s.fallStarted = true;
                            s.fallVelDeg = s.weapon == WeaponKind.Shotgun ? 230f : 175f;
                            s.hitStop = 0.032f;
                        }
                    }
                    else
                    {
                        s.stagger = 1f;
                        s.hitStop = 0.024f;
                    }
                }

                s.bullets[bi] = b;
                if (b.x > s.lastStageWidth + 60f)
                {
                    s.bullets.RemoveAt(bi);
                }
            }

            // Step soldier collapse
            if (s.fallStarted)
            {
                s.fallVelDeg += 355f * dt;
                s.fallAngleDeg += s.fallVelDeg * dt;
                if (s.fallAngleDeg > MaxFallAngleDeg)
                {
                    s.fallAngleDeg = MaxFallAngleDeg;
                    s.fallVelDeg = -s.fallVelDeg * 0.18f;
                    if (Mathf.Abs(s.fallVelDeg) < 14f) s.fallVelDeg = 0f;
                }
                float maxShift = s.weapon == WeaponKind.Shotgun ? 18f : 11f;
                float shiftSpd = s.weapon == WeaponKind.Shotgun ? 42f : 24f;
                s.fallX = Mathf.Min(maxShift, s.fallX + shiftSpd * dt);
            }

            // Step blood droplets
            float floorY = s.lastBarHeight - FloorPadding - 0.5f;
            for (int di = s.blood.Count - 1; di >= 0; di--)
            {
                BloodDrop d = s.blood[di];
                d.life += dt;
                d.vy += 265f * dt;
                d.vx *= Mathf.Pow(0.55f, dt);
                d.x += d.vx * dt;
                d.y += d.vy * dt;

                if (d.y >= floorY)
                {
                    if (s.splats.Count < 42)
                    {
                        s.splats.Add(new FloorSplat
                        {
                            x = d.x,
                            w = 2f + RandRange(0f, 5.5f),
                            h = 1.4f + RandRange(0f, 1.6f),
                            color = d.color
                        });
                    }
                    s.blood.RemoveAt(di);
                }
                else if (d.life >= d.maxLife)
                {
                    s.blood.RemoveAt(di);
                }
                else
                {
                    s.blood[di] = d;
                }
            }

            // Step casings
            for (int ci = s.casings.Count - 1; ci >= 0; ci--)
            {
                Casing c = s.casings[ci];
                c.life += dt;
                c.vy += 290f * dt;
                c.x += c.vx * dt;
                c.y += c.vy * dt;
                c.rotDeg += c.vrotDeg * dt;
                if (c.y >= floorY || c.life >= 1.2f)
                {
                    s.casings.RemoveAt(ci);
                }
                else
                {
                    s.casings[ci] = c;
                }
            }
        }
    }

    public void Draw(int navIndex, Rect stageRect, float visualAlpha)
    {
        if (navIndex < 0 || navIndex >= SlotCount || navIndex == 2 || visualAlpha <= 0.005f) return;
        if (stageRect.width < 90f) return;
        if (Event.current.type != EventType.Repaint) return;

        SlotState s = _slots[navIndex];
        if (!s.started) return;

        EnsureResources();

        float stageW = stageRect.width;
        float stageH = stageRect.height;
        s.lastStageWidth = stageW;
        s.lastBarHeight = stageH;

        Color prevColor = GUI.color;
        Matrix4x4 prevMatrix = GUI.matrix;

        GUI.BeginGroup(stageRect);

        // Subtle ground hairline
        if (_pixelTex != null)
        {
            GUI.color = new Color(0f, 0f, 0f, 0.38f * visualAlpha);
            GUI.DrawTexture(new Rect(0f, stageH - FloorPadding, stageW, FloorPadding), _pixelTex);

            // Floor blood splats
            for (int i = 0; i < s.splats.Count; i++)
            {
                FloorSplat sp = s.splats[i];
                Color c = sp.color;
                c.a *= visualAlpha;
                GUI.color = c;
                GUI.DrawTexture(new Rect(sp.x, stageH - FloorPadding - sp.h * 0.4f, sp.w, sp.h), _pixelTex);
            }
        }

        // Tactical soldier silhouette (already facing left with scoped rifle held in hands)
        float soldierCenterX = stageW - 34f;
        if (_soldierTex != null)
        {
            float sH = stageH - 7f;
            float aspect = _soldierTex.width / (float)Mathf.Max(1, _soldierTex.height);
            float sW = sH * aspect;
            float pivotX = soldierCenterX + s.fallX + (s.stagger * 4f);
            float pivotY = stageH - FloorPadding;
            float angleDeg = s.fallAngleDeg + (s.stagger * 8f);

            GUIUtility.RotateAroundPivot(angleDeg, new Vector2(pivotX, pivotY));
            GUI.color = new Color(1f, 1f, 1f, visualAlpha);
            GUI.DrawTexture(new Rect(pivotX - sW * 0.5f, pivotY - sH, sW, sH), _soldierTex, ScaleMode.StretchToFill);
            GUI.matrix = prevMatrix;
        }

        // Blood droplets bursting out back of head
        if (_dotTex != null)
        {
            for (int i = 0; i < s.blood.Count; i++)
            {
                BloodDrop d = s.blood[i];
                Color c = d.color;
                c.a *= visualAlpha;
                GUI.color = c;
                float dia = d.radius * 2f;
                GUI.DrawTexture(new Rect(d.x - d.radius, d.y - d.radius, dia, dia), _dotTex);
            }
        }

        // Crisp pure-white tracer tail + pure-black pointed bullet capsule (incoming & exiting)
        for (int i = 0; i < s.bullets.Count; i++)
        {
            Bullet b = s.bullets[i];
            if (b.x > stageW + 44f) continue;

            float spd = Mathf.Sqrt(b.vx * b.vx + b.vy * b.vy);
            if (spd < 0.001f) spd = 1f;
            float dx = b.vx / spd;
            float dy = b.vy / spd;
            float angleDeg = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;

            if (_tracerTex != null)
            {
                float tailThickness = Mathf.Max(1.8f, b.size * 0.9f);
                float tailEndX = b.x - dx * (b.size * 1.9f);
                float tailEndY = b.y - dy * (b.size * 1.9f);
                GUIUtility.RotateAroundPivot(angleDeg, new Vector2(tailEndX, tailEndY));
                GUI.color = new Color(1f, 1f, 1f, visualAlpha);
                GUI.DrawTexture(new Rect(tailEndX - b.trailLen, tailEndY - tailThickness * 0.5f, b.trailLen, tailThickness), _tracerTex);
                GUI.matrix = prevMatrix;
            }

            if (_bulletTex != null)
            {
                float bw = b.size * 3.8f;
                float bh = b.size * 1.6f;
                GUIUtility.RotateAroundPivot(angleDeg, new Vector2(b.x, b.y));
                GUI.color = new Color(1f, 1f, 1f, visualAlpha);
                GUI.DrawTexture(new Rect(b.x - bw * 0.58f, b.y - bh * 0.5f, bw, bh), _bulletTex);
                GUI.matrix = prevMatrix;
            }
        }

        // Ejected pure-black shell casings
        if (_pixelTex != null)
        {
            GUI.color = new Color(0.02f, 0.02f, 0.02f, visualAlpha);
            for (int i = 0; i < s.casings.Count; i++)
            {
                Casing c = s.casings[i];
                GUIUtility.RotateAroundPivot(c.rotDeg, new Vector2(c.x, c.y));
                GUI.DrawTexture(new Rect(c.x - 2.3f, c.y - 0.9f, 4.6f, 1.8f), _pixelTex);
                GUI.matrix = prevMatrix;
            }
        }

        // Weapon silhouette + crisp white muzzle flash
        ComputeWeaponLayout(s.weapon, stageW, stageH, out float wx, out float wy, out float ww, out float wh, out float mx, out float my, out float kickAmt, out float kickRotDeg, out float flashSize);

        if (s.muzzleFlash > 0.05f && _muzzleTex != null)
        {
            float sz = flashSize * (0.65f + 0.55f * s.muzzleFlash);
            float fx = mx - s.recoil * kickAmt * 0.45f;
            GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(s.muzzleFlash * 1.1f) * visualAlpha);
            GUI.DrawTexture(new Rect(fx - sz * 0.15f, my - sz * 0.5f, sz * 1.15f, sz), _muzzleTex);
        }

        Texture2D wTex = GetWeaponTex(s.weapon);
        if (wTex != null)
        {
            float px = wx + ww * 0.22f - s.recoil * kickAmt;
            float py = wy + wh * 0.52f;
            GUIUtility.RotateAroundPivot(s.recoil * kickRotDeg, new Vector2(px, py));
            GUI.color = new Color(1f, 1f, 1f, visualAlpha);
            GUI.DrawTexture(new Rect(px - ww * 0.22f, py - wh * 0.52f, ww, wh), wTex, ScaleMode.StretchToFill);
            GUI.matrix = prevMatrix;
        }

        GUI.EndGroup();
        GUI.matrix = prevMatrix;
        GUI.color = prevColor;
    }

    private Texture2D GetWeaponTex(WeaponKind kind)
    {
        if (kind == WeaponKind.Pistol) return _pistolTex;
        if (kind == WeaponKind.Shotgun) return _shotgunTex;
        return _rifleTex;
    }

    private void ComputeWeaponLayout(
        WeaponKind kind,
        float stageW,
        float barH,
        out float wx, out float wy, out float ww, out float wh,
        out float mx, out float my,
        out float kickAmt, out float kickRotDeg, out float flashSize)
    {
        float baseScale = barH / 56f;
        float widthScale = stageW < 155f ? Mathf.Clamp(stageW / 155f, 0.70f, 1f) : 1f;
        float scale = baseScale * widthScale;
        Texture2D tex = GetWeaponTex(kind);
        float aspect = (tex != null && tex.height > 0) ? (tex.width / (float)tex.height) : 3.2f;

        if (kind == WeaponKind.Pistol)
        {
            ww = 64f * scale;
            wh = ww / Mathf.Max(0.5f, aspect);
            wx = 4f;
            wy = 9f * baseScale;
            mx = wx + ww * 0.985f;
            my = wy + wh * 0.21f;
            kickAmt = 6.5f * scale;
            kickRotDeg = -12.5f;
            flashSize = 13f * scale;
        }
        else if (kind == WeaponKind.Shotgun)
        {
            ww = 86f * scale;
            wh = ww / Mathf.Max(0.5f, aspect);
            wx = 2f;
            wy = 10f * baseScale;
            mx = wx + ww * 0.985f;
            my = wy + wh * 0.17f;
            kickAmt = 10f * scale;
            kickRotDeg = -10.5f;
            flashSize = 18f * scale;
        }
        else
        {
            ww = 86f * scale;
            wh = ww / Mathf.Max(0.5f, aspect);
            wx = 2f;
            wy = 8f * baseScale;
            mx = wx + ww * 0.985f;
            my = wy + wh * 0.24f;
            kickAmt = 5.5f * scale;
            kickRotDeg = -5.2f;
            flashSize = 15f * scale;
        }
    }

    private void SpawnBlood(SlotState s, float x, float y, int count, float speedScale, bool isShotgun)
    {
        for (int i = 0; i < count; i++)
        {
            float spread = isShotgun ? 1.15f : 0.72f;
            float angle = (RandRange(0f, 1f) - 0.42f) * spread;
            float spd = (55f + RandRange(0f, isShotgun ? 175f : 125f)) * speedScale;
            float pick = RandRange(0f, 1f);
            Color col = pick < 0.42f
                ? new Color(0.03f, 0.01f, 0.01f, 1f)
                : (pick < 0.78f ? new Color(0.20f, 0.00f, 0.02f, 1f) : new Color(0.37f, 0.01f, 0.04f, 1f));

            s.blood.Add(new BloodDrop
            {
                x = x + (RandRange(0f, 1f) - 0.5f) * 3f,
                y = y + (RandRange(0f, 1f) - 0.5f) * 4f,
                vx = Mathf.Cos(angle) * spd,
                vy = Mathf.Sin(angle) * spd - (18f + RandRange(0f, 48f)),
                radius = 1.2f + RandRange(0f, isShotgun ? 2.6f : 2.1f),
                life = 0f,
                maxLife = 0.75f + RandRange(0f, 0.9f),
                color = col
            });
        }
    }

    private float RandRange(float min, float max)
    {
        return min + (float)_rng.NextDouble() * (max - min);
    }

    public void Dispose()
    {
        DestroyTex(ref _bulletTex);
        DestroyTex(ref _tracerTex);
        DestroyTex(ref _muzzleTex);
        DestroyTex(ref _dotTex);
        DestroyTex(ref _pixelTex);
        _resourcesLoaded = false;
    }

    private static void DestroyTex(ref Texture2D tex)
    {
        if (tex != null)
        {
            UnityEngine.Object.Destroy(tex);
            tex = null;
        }
    }

    private static Texture2D MakeSolidPixelTex(Color c)
    {
        Texture2D t = new Texture2D(1, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        t.SetPixel(0, 0, c);
        t.Apply();
        return t;
    }

    private static Texture2D MakeBulletCapsuleTex(int w, int h)
    {
        Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        Color clear = new Color(0f, 0f, 0f, 0f);
        Color black = new Color(0.02f, 0.02f, 0.02f, 1f);
        for (int y = 0; y < h; y++)
        {
            float ny = (y + 0.5f) / h * 2f - 1f; // -1..1
            float ay = Mathf.Abs(ny);
            for (int x = 0; x < w; x++)
            {
                float nx = (x + 0.5f) / w; // 0..1
                float halfHeight;
                if (nx <= 0.56f)
                {
                    halfHeight = 0.78f;
                }
                else
                {
                    float u = (nx - 0.56f) / 0.44f; // 0..1 ogive nose
                    halfHeight = 0.78f * Mathf.Sqrt(Mathf.Max(0f, 1f - u * u));
                }
                float edge = halfHeight - ay;
                float a = Mathf.Clamp01(edge / 0.14f);
                t.SetPixel(x, y, a > 0.01f ? new Color(black.r, black.g, black.b, a) : clear);
            }
        }
        t.Apply();
        return t;
    }

    private static Texture2D MakeTracerGradientTex(int w, int h)
    {
        Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        for (int y = 0; y < h; y++)
        {
            float vy = 1f - Mathf.Abs((y + 0.5f) / h * 2f - 1f) * 0.45f;
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)(w - 1);
                float a = Mathf.Pow(u, 1.35f) * vy;
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        t.Apply();
        return t;
    }

    private static Texture2D MakeMuzzleFlashTex(int w, int h)
    {
        Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        for (int y = 0; y < h; y++)
        {
            float ny = (y + 0.5f) / h * 2f - 1f;
            for (int x = 0; x < w; x++)
            {
                float nx = (x + 0.5f) / w;
                float mainSpike = Mathf.Clamp01(1f - Mathf.Abs(ny) / Mathf.Max(0.05f, (1f - nx) * 0.48f)) * (1f - nx * 0.65f);
                float diag = Mathf.Clamp01(1f - Mathf.Abs(Mathf.Abs(ny) - nx * 1.4f) / 0.24f) * Mathf.Clamp01(1f - nx * 1.85f);
                float core = Mathf.Clamp01(1f - Mathf.Sqrt((nx - 0.14f) * (nx - 0.14f) * 9f + ny * ny * 5f));
                float a = Mathf.Clamp01(Mathf.Max(mainSpike, Mathf.Max(diag * 0.9f, core)));
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        t.Apply();
        return t;
    }

    private static Texture2D MakeCircleTex(int size)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        for (int y = 0; y < size; y++)
        {
            float ny = (y + 0.5f) / size * 2f - 1f;
            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f) / size * 2f - 1f;
                float d = Mathf.Sqrt(nx * nx + ny * ny);
                float a = Mathf.Clamp01((1f - d) / 0.22f);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        t.Apply();
        return t;
    }
}
