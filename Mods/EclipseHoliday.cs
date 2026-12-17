/*
 * Eclipse Menu  Mods/EclipseHoliday.cs
 * A brand-new mod menu for Gorilla Tag with over 1000+ mods
 *
 * Copyright (C) 2026  HZMGTX
 * https://github.com/HZMGTX/Eclipse-Menu
 *
 * This program is free software: you can redistribute it and/or modify
 * it under the terms of the GNU General Public License as published by
 * the Free Software Foundation, either version 3 of the License, or
 * (at your option) any later version.
 *
 * This program is distributed in the hope that it will be useful,
 * but WITHOUT ANY WARRANTY; without even the implied warranty of
 * MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
 * GNU General Public License for more details.
 *
 * You should have received a copy of the GNU General Public License
 * along with this program.  If not, see <https://www.gnu.org/licenses/>.
 */

using Eclipse.Utilities;
using GorillaLocomotion;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using static Eclipse.Menu.Main;
using static Eclipse.Mods.Custom;
using Random = UnityEngine.Random;

namespace Eclipse.Mods
{
    public static partial class EclipseMods
    {
        private static readonly Color HolidayRed = new Color(0.88f, 0.1f, 0.14f);
        private static readonly Color HolidayGreen = new Color(0.08f, 0.64f, 0.3f);
        private static readonly Color HolidayGold = new Color(1f, 0.8f, 0.26f);
        private static readonly Color HolidayBlue = new Color(0.24f, 0.52f, 1f);
        private static readonly Color HolidaySilver = new Color(0.86f, 0.89f, 0.96f);

        private const int HolidayDing = 244;
        private const int HolidayChime = 213;

        private static void HolidaySound(int sound, bool left, float volume)
        {
            if (VRRig.LocalRig != null)
                VRRig.LocalRig.PlayHandTapLocal(sound, left, volume);
        }

        private static void HolidayBuzz(bool left, float strength, float duration)
        {
            if (GorillaTagger.Instance != null)
                GorillaTagger.Instance.StartVibration(left, GorillaTagger.Instance.tapHapticStrength * strength, duration);
        }

        private static Gradient holidayFadeOut;

        private static Gradient HolidayFadeOut
        {
            get
            {
                if (holidayFadeOut != null)
                    return holidayFadeOut;

                holidayFadeOut = new Gradient();
                holidayFadeOut.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
                return holidayFadeOut;
            }
        }

        private static ParticleSystem HolidayGlitter(string name, int most, Material material, float gravity)
        {
            ParticleSystem made = MakeParticles(name, null, particles =>
            {
                var main = particles.main;
                main.loop = true;
                main.startSpeed = 0f;
                main.maxParticles = most;
                main.gravityModifier = gravity;
                main.scalingMode = ParticleSystemScalingMode.Local;

                var emission = particles.emission;
                emission.enabled = false;

                var fade = particles.colorOverLifetime;
                fade.enabled = true;
                fade.color = new ParticleSystem.MinMaxGradient(HolidayFadeOut);
            });

            made.transform.localScale = Vector3.one;
            if (material != null)
                made.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
            return made;
        }

        private static void HolidayEmit(ParticleSystem system, Vector3 at, Vector3 velocity, float size, float life, Color color)
        {
            if (system == null)
                return;

            ParticleSystem.EmitParams spark = new ParticleSystem.EmitParams
            {
                position = at,
                velocity = velocity,
                startSize = size,
                startLifetime = life,
                startColor = color
            };
            system.Emit(spark, 1);
        }

        private static Piece HolidayDecal(PrimitiveType type, Color color)
        {
            Piece piece = MakePiece(type, color, Vector3.one);
            piece.Renderer.sharedMaterial.renderQueue = DecalQueue;
            return piece;
        }

        private static void HolidayPlace(Piece piece, Vector3 at, Quaternion turn, Vector3 size)
        {
            Transform body = piece.Object.transform;
            body.SetPositionAndRotation(at, turn);
            body.localScale = size;
        }

        private static bool HolidayMissing(Piece piece) => piece == null || !piece.Alive;

        private sealed class GiftPresent
        {
            public Piece Box, RibbonAcross, RibbonAlong, BowLeft, BowRight, Knot, Canopy;
            public LineRenderer Strings;
            public Vector3 At;
            public float Ground, Born, Landed, Seed, Yaw;
            public bool Active;
            public Color Wrap, Ribbon;
        }

        private const int GiftMost = 3;
        private const float GiftSize = 0.2f;
        private const float GiftWait = 30f;
        private const float GiftShowFor = 2.8f;
        private static readonly GiftPresent[] giftPresents = new GiftPresent[GiftMost];
        private static readonly Vector3[] giftStringPoints = new Vector3[8];

        private static readonly string[] GiftSurprises =
        {
            "a star!", "a comet!", "a tiny moon!", "a snowflake!", "a shooting star!", "a little planet!", "stardust!",
            "a candy cane!", "hot cocoa!", "a jingle bell!", "a gingerbread rocket!", "an aurora!", "a pocket galaxy!",
            "a lump of space coal!", "a wish!", "a snow angel!", "a cosy scarf!", "a frosty nebula!"
        };

        private static readonly Color[] GiftWraps =
        {
            new Color(0.88f, 0.1f, 0.14f), new Color(0.08f, 0.6f, 0.3f), new Color(0.24f, 0.46f, 0.95f),
            new Color(0.62f, 0.3f, 0.9f), new Color(0.95f, 0.95f, 0.98f), new Color(0.98f, 0.55f, 0.15f)
        };

        private static readonly Color[] GiftRibbons =
        {
            new Color(1f, 0.82f, 0.3f), new Color(1f, 0.96f, 0.88f), new Color(0.9f, 0.12f, 0.18f)
        };

        private static Mesh giftCanopyMesh;
        private static TextMeshPro giftText;
        private static Piece giftSurpriseStar;
        private static Vector3 giftShownFrom;
        private static float giftNext = -1f, giftShownAt = -100f;
        private static int giftOpened, giftSessionOpened;
        private static bool giftUnlocked;

        public static void GiftDrop()
        {
            float now = Time.time;
            float dt = Time.deltaTime;
            float scale = Scale;

            if (giftNext < 0f)
                giftNext = now + 4f;

            if (now >= giftNext)
            {
                giftNext = now + Random.Range(20f, 40f);
                GiftSpawn(now, scale);
            }

            Vector3 left = LeftHand;
            Vector3 right = RightHand;
            float size = GiftSize * scale;
            float reach = size * 0.65f + 0.07f * scale;

            for (int i = 0; i < GiftMost; i++)
            {
                GiftPresent gift = giftPresents[i];
                if (gift == null || !gift.Active)
                    continue;

                GiftEnsure(gift);
                float age = now - gift.Born;
                Quaternion turn;
                Vector3 centre;
                float canopy;
                float alpha = 1f;

                if (gift.Landed < 0f)
                {
                    gift.At.y -= 0.34f * scale * dt;
                    Vector3 sway = new Vector3(Mathf.Sin(age * 1.1f + gift.Seed), 0f, Mathf.Cos(age * 0.9f + gift.Seed)) * (0.12f * scale);
                    centre = gift.At + sway;
                    turn = Quaternion.Euler(Mathf.Sin(age * 1.3f + gift.Seed) * 9f, gift.Yaw + age * 12f, Mathf.Cos(age * 1.1f + gift.Seed) * 9f);
                    canopy = 1f;

                    if (centre.y - size * 0.5f <= gift.Ground)
                    {
                        gift.At = centre;
                        gift.At.y = gift.Ground + size * 0.5f;
                        gift.Yaw += age * 12f;
                        gift.Landed = now;
                        centre = gift.At;
                        float distance = Vector3.Distance(centre, Head.position);
                        if (distance < 6f * scale)
                            HolidaySound(HolidayDing, false, 0.06f);
                    }
                }
                else
                {
                    float since = now - gift.Landed;
                    if (since > GiftWait + 1.5f)
                    {
                        GiftHide(gift);
                        continue;
                    }

                    if (since > GiftWait)
                        alpha = 1f - (since - GiftWait) / 1.5f;

                    float settle = Mathf.Clamp01(since / 0.35f);
                    float bounce = Mathf.Sin(settle * Mathf.PI) * 0.06f * scale * (1f - settle);
                    centre = gift.At + Vector3.up * bounce;
                    turn = Quaternion.Euler(0f, gift.Yaw, 0f);
                    canopy = 1f - Mathf.Clamp01(since / 1.2f);
                }

                if ((left - centre).sqrMagnitude < reach * reach)
                {
                    GiftOpen(gift, centre, now, true);
                    continue;
                }

                if ((right - centre).sqrMagnitude < reach * reach)
                {
                    GiftOpen(gift, centre, now, false);
                    continue;
                }

                GiftDraw(gift, centre, turn, size, alpha, canopy, now);
            }

            GiftShowSurprise(now, scale);
        }

        private static void GiftSpawn(float now, float scale)
        {
            GiftPresent gift = null;
            for (int i = 0; i < GiftMost; i++)
            {
                if (giftPresents[i] == null)
                    giftPresents[i] = new GiftPresent();
                if (!giftPresents[i].Active)
                {
                    gift = giftPresents[i];
                    break;
                }
            }

            if (gift == null)
                return;

            int layers = GTPlayer.Instance.locomotionEnabledLayers;
            Vector3 body = BodyPosition;
            float angle = Random.Range(0f, Mathf.PI * 2f);
            Vector3 flat = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (Random.Range(0.8f, 1.6f) * scale);
            Vector3 below = body + flat;

            float top = body.y + 3.2f * scale;
            if (Physics.Raycast(below, Vector3.up, out RaycastHit roof, 3.2f * scale, layers, QueryTriggerInteraction.Ignore))
                top = roof.point.y - 0.35f * scale;

            float ground = Feet.y;
            if (Physics.Raycast(new Vector3(below.x, top, below.z), Vector3.down, out RaycastHit floor, 20f * scale, layers, QueryTriggerInteraction.Ignore))
                ground = floor.point.y;

            if (top < ground + GiftSize * scale * 3f)
                top = ground + GiftSize * scale * 3f;

            gift.At = new Vector3(below.x, top, below.z);
            gift.Ground = ground;
            gift.Born = now;
            gift.Landed = -1f;
            gift.Seed = Random.value * 100f;
            gift.Yaw = Random.Range(0f, 360f);
            gift.Wrap = GiftWraps[Random.Range(0, GiftWraps.Length)];
            gift.Ribbon = GiftRibbons[Random.Range(0, GiftRibbons.Length)];
            gift.Active = true;
            GiftEnsure(gift);
            GiftShow(gift, true);
        }

        private static void GiftEnsure(GiftPresent gift)
        {
            if (HolidayMissing(gift.Box))
                gift.Box = MakePiece(PrimitiveType.Cube, Color.white, Vector3.one);
            if (HolidayMissing(gift.RibbonAcross))
                gift.RibbonAcross = HolidayDecal(PrimitiveType.Cube, Color.white);
            if (HolidayMissing(gift.RibbonAlong))
                gift.RibbonAlong = HolidayDecal(PrimitiveType.Cube, Color.white);
            if (HolidayMissing(gift.BowLeft))
                gift.BowLeft = HolidayDecal(PrimitiveType.Sphere, Color.white);
            if (HolidayMissing(gift.BowRight))
                gift.BowRight = HolidayDecal(PrimitiveType.Sphere, Color.white);
            if (HolidayMissing(gift.Knot))
                gift.Knot = HolidayDecal(PrimitiveType.Sphere, Color.white);
            if (HolidayMissing(gift.Canopy))
                gift.Canopy = MakeShaped(GiftCanopyMesh, Color.white);

            if (gift.Strings == null)
            {
                gift.Strings = MakeLine("Eclipse_GiftStrings", 0.004f);
                gift.Strings.positionCount = giftStringPoints.Length;
            }
        }

        private static void GiftShow(GiftPresent gift, bool shown)
        {
            ShowPiece(gift.Box, shown);
            ShowPiece(gift.RibbonAcross, shown);
            ShowPiece(gift.RibbonAlong, shown);
            ShowPiece(gift.BowLeft, shown);
            ShowPiece(gift.BowRight, shown);
            ShowPiece(gift.Knot, shown);
            ShowPiece(gift.Canopy, shown);
            if (gift.Strings != null)
                gift.Strings.enabled = shown;
        }

        private static void GiftHide(GiftPresent gift)
        {
            gift.Active = false;
            GiftShow(gift, false);
        }

        private static void GiftDraw(GiftPresent gift, Vector3 centre, Quaternion turn, float size, float alpha, float canopy, float now)
        {
            HolidayPlace(gift.Box, centre, turn, Vector3.one * size);
            SetAlpha(gift.Box, gift.Wrap, alpha);

            HolidayPlace(gift.RibbonAcross, centre, turn, new Vector3(1.04f, 1.04f, 0.2f) * size);
            SetAlpha(gift.RibbonAcross, gift.Ribbon, alpha);
            HolidayPlace(gift.RibbonAlong, centre, turn, new Vector3(0.2f, 1.04f, 1.04f) * size);
            SetAlpha(gift.RibbonAlong, gift.Ribbon, alpha);

            Vector3 knot = centre + turn * (Vector3.up * (0.56f * size));
            HolidayPlace(gift.Knot, knot, turn, Vector3.one * (0.17f * size));
            SetAlpha(gift.Knot, gift.Ribbon, alpha);
            HolidayPlace(gift.BowLeft, centre + turn * (new Vector3(-0.15f, 0.62f, 0f) * size), turn * Quaternion.Euler(0f, 0f, 32f), new Vector3(0.32f, 0.15f, 0.17f) * size);
            SetAlpha(gift.BowLeft, gift.Ribbon, alpha);
            HolidayPlace(gift.BowRight, centre + turn * (new Vector3(0.15f, 0.62f, 0f) * size), turn * Quaternion.Euler(0f, 0f, -32f), new Vector3(0.32f, 0.15f, 0.17f) * size);
            SetAlpha(gift.BowRight, gift.Ribbon, alpha);

            bool open = canopy > 0.01f;
            ShowPiece(gift.Canopy, open);
            gift.Strings.enabled = open;
            if (!open)
                return;

            float width = 1.3f * size * canopy;
            Vector3 top = centre + turn * (Vector3.up * (2.4f * size * Mathf.Lerp(0.4f, 1f, canopy)));
            HolidayPlace(gift.Canopy, top, turn, new Vector3(width, 0.62f * size * canopy, width));
            float glow = 0.5f + 0.12f * Mathf.Sin(now * 3f + gift.Seed);
            SetAlpha(gift.Canopy, Color.Lerp(Accent, Color.white, 0.25f), glow * canopy * alpha);

            for (int k = 0; k < 4; k++)
            {
                float a = (k * 90f + 45f) * Mathf.Deg2Rad;
                giftStringPoints[k * 2] = top + turn * (new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (width * 0.92f));
                giftStringPoints[k * 2 + 1] = knot;
            }

            gift.Strings.SetPositions(giftStringPoints);
            gift.Strings.startWidth = gift.Strings.endWidth = 0.004f * Scale;
            gift.Strings.startColor = gift.Strings.endColor = WithAlpha(Color.white, 0.6f * canopy * alpha);
        }

        private static void GiftOpen(GiftPresent gift, Vector3 at, float now, bool left)
        {
            GiftHide(gift);
            Burst(at, 45, 1.8f, true);
            Burst(at, 16, 0.8f, false);
            HolidaySound(HolidayChime, left, 0.35f);
            HolidayBuzz(left, 0.6f, 0.08f);

            giftOpened++;
            giftSessionOpened++;
            if (giftSessionOpened >= 10 && !giftUnlocked)
            {
                giftUnlocked = true;
                Eclipse.Menu.Main.EclipseUnlock("Gift Giver");
            }

            if (giftText == null)
                giftText = MakeWristText("Eclipse_GiftSurprise", Color.white);

            string surprise = GiftSurprises[Random.Range(0, GiftSurprises.Length)];
            giftText.text = surprise + "\n<size=55%>gift " + giftOpened + "</size>";
            giftShownFrom = at;
            giftShownAt = now;
        }

        private static void GiftShowSurprise(float now, float scale)
        {
            float shown = now - giftShownAt;
            bool showing = shown < GiftShowFor;
            ShowText(giftText, showing);
            ShowPiece(giftSurpriseStar, showing);
            if (!showing || giftText == null)
                return;

            float alpha = Mathf.Clamp01((GiftShowFor - shown) / 0.8f) * Mathf.Clamp01(shown / 0.15f);
            Vector3 at = giftShownFrom + Vector3.up * ((0.2f + 0.1f * shown) * scale);
            PlaceToyText(giftText, at, 0.07f);
            giftText.color = WithAlpha(Color.Lerp(HolidayGold, Color.white, 0.35f), alpha);

            EnsureStar(ref giftSurpriseStar, HolidayGold, 0.1f);
            float pop = Mathf.Min(1f, shown / 0.25f);
            HolidayPlace(giftSurpriseStar, at + Vector3.up * (0.12f * scale), Quaternion.Euler(0f, now * 120f, 20f), Vector3.one * (0.09f * scale * pop));
            SetAlpha(giftSurpriseStar, HolidayGold, alpha);
        }

        private static Mesh GiftCanopyMesh
        {
            get
            {
                if (giftCanopyMesh != null)
                    return giftCanopyMesh;

                List<Vector3> vertices = new List<Vector3>();
                List<int> triangles = new List<int>();
                const int rings = 6;
                const int slices = 16;
                for (int ring = 0; ring < rings; ring++)
                {
                    float low = ring * Mathf.PI * 0.5f / rings;
                    float high = (ring + 1) * Mathf.PI * 0.5f / rings;
                    for (int slice = 0; slice < slices; slice++)
                    {
                        float a = slice * Mathf.PI * 2f / slices;
                        float b = (slice + 1) * Mathf.PI * 2f / slices;
                        Vector3 a0 = new Vector3(Mathf.Cos(a) * Mathf.Cos(low), Mathf.Sin(low), Mathf.Sin(a) * Mathf.Cos(low));
                        Vector3 b0 = new Vector3(Mathf.Cos(b) * Mathf.Cos(low), Mathf.Sin(low), Mathf.Sin(b) * Mathf.Cos(low));
                        Vector3 a1 = new Vector3(Mathf.Cos(a) * Mathf.Cos(high), Mathf.Sin(high), Mathf.Sin(a) * Mathf.Cos(high));
                        Vector3 b1 = new Vector3(Mathf.Cos(b) * Mathf.Cos(high), Mathf.Sin(high), Mathf.Sin(b) * Mathf.Cos(high));
                        AddSheet(vertices, triangles, a0, b0, b1);
                        if (ring < rings - 1)
                            AddSheet(vertices, triangles, a0, b1, a1);
                    }
                }

                return giftCanopyMesh = FinishMesh("EclipseGiftCanopy", vertices, triangles);
            }
        }

        public static void DisableGiftDrop()
        {
            for (int i = 0; i < GiftMost; i++)
            {
                GiftPresent gift = giftPresents[i];
                if (gift == null)
                    continue;

                DiscardPiece(ref gift.Box);
                DiscardPiece(ref gift.RibbonAcross);
                DiscardPiece(ref gift.RibbonAlong);
                DiscardPiece(ref gift.BowLeft);
                DiscardPiece(ref gift.BowRight);
                DiscardPiece(ref gift.Knot);
                DiscardPiece(ref gift.Canopy);
                DestroyLine(ref gift.Strings);
                gift.Active = false;
                giftPresents[i] = null;
            }

            DestroyText(ref giftText);
            DiscardPiece(ref giftSurpriseStar);
            giftNext = -1f;
            giftShownAt = -100f;
            giftOpened = 0;
        }

        private const int LightsBulbs = 22;
        private const int LightsWirePoints = 66;
        private static readonly Piece[] lightsBulbs = new Piece[LightsBulbs];
        private static readonly Vector3[] lightsWire = new Vector3[LightsWirePoints];
        private static readonly ParticleSystem.Particle[] lightsHalos = new ParticleSystem.Particle[LightsBulbs];
        private static LineRenderer lightsLine;
        private static ParticleSystem lightsGlow;
        private static Vector3 lightsCentre;
        private static float lightsSpin;
        private static bool lightsPlaced;

        private static readonly Color[] LightsColors =
        {
            new Color(1f, 0.16f, 0.16f), new Color(1f, 0.78f, 0.2f), new Color(0.15f, 0.9f, 0.35f),
            new Color(0.25f, 0.55f, 1f), new Color(1f, 0.4f, 0.85f)
        };

        public static void StringLights()
        {
            float now = Time.time;
            float dt = Time.deltaTime;
            float scale = Scale;

            Vector3 target = BodyPosition + Vector3.down * (0.14f * scale);
            if (!lightsPlaced)
            {
                lightsCentre = target;
                lightsPlaced = true;
            }
            else
                lightsCentre = Vector3.Lerp(lightsCentre, target, 1f - Mathf.Exp(-7f * dt));

            if ((lightsCentre - target).sqrMagnitude > 4f * scale * scale)
                lightsCentre = target;

            lightsSpin = (lightsSpin + 9f * dt) % 360f;
            float spin = lightsSpin * Mathf.Deg2Rad;
            Vector3 lag = Vector3.ClampMagnitude(lightsCentre - target, 0.12f * scale);
            Vector3 centre = target + lag;
            float radius = 0.44f * scale;
            float sag = 0.07f * scale;

            for (int i = 0; i < LightsWirePoints; i++)
            {
                float angle = i * Mathf.PI * 2f / LightsWirePoints;
                lightsWire[i] = LightsLoopPoint(centre, angle, spin, radius, sag, lag);
            }

            if (lightsLine == null)
            {
                lightsLine = MakeLine("Eclipse_StringLightsWire", 0.006f);
                lightsLine.positionCount = LightsWirePoints;
                lightsLine.loop = true;
            }

            lightsLine.SetPositions(lightsWire);
            lightsLine.startWidth = lightsLine.endWidth = 0.006f * scale;
            lightsLine.startColor = lightsLine.endColor = new Color(0.05f, 0.28f, 0.12f, 1f);

            if (lightsGlow == null)
                lightsGlow = HolidayGlitter("Eclipse_StringLightsGlow", LightsBulbs, SkySoft, 0f);

            int pattern = (int)(now / 8f) % 3;
            for (int i = 0; i < LightsBulbs; i++)
            {
                float angle = (i + 0.5f) * Mathf.PI * 2f / LightsBulbs;
                Vector3 at = LightsLoopPoint(centre, angle, spin, radius, sag, lag) + Vector3.down * (0.022f * scale);

                float bright;
                switch (pattern)
                {
                    case 0:
                        bright = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(now * 6f - i * 0.85f), 4f);
                        break;
                    case 1:
                        bright = 0.5f + 0.5f * Mathf.Sin(now * 3.2f + (i % 2) * Mathf.PI);
                        break;
                    default:
                        bright = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(now * (2.1f + (i * 7 % 5) * 0.9f) + i * 2.3f), 2f);
                        break;
                }

                bright = 0.22f + 0.78f * bright;
                Color color = LightsColors[i % LightsColors.Length];

                Piece bulb = Ensure(ref lightsBulbs[i], PrimitiveType.Sphere, Color.white);
                HolidayPlace(bulb, at, Quaternion.identity, new Vector3(0.022f, 0.034f, 0.022f) * scale);
                Color dim = new Color(color.r * 0.35f, color.g * 0.35f, color.b * 0.35f, 1f);
                SetColor(bulb, Color.Lerp(dim, Color.Lerp(color, Color.white, 0.3f), bright));

                ParticleSystem.Particle halo = lightsHalos[i];
                halo.position = at;
                halo.startSize = (0.05f + 0.07f * bright) * scale;
                halo.startColor = WithAlpha(color, 0.65f * bright);
                halo.startLifetime = 100f;
                halo.remainingLifetime = 100f;
                lightsHalos[i] = halo;
            }

            lightsGlow.SetParticles(lightsHalos, LightsBulbs);
        }

        private static Vector3 LightsLoopPoint(Vector3 centre, float angle, float spin, float radius, float sag, Vector3 lag)
        {
            float turn = angle + spin;
            float reach = radius * (1f + 0.06f * Mathf.Sin(angle * 2f + 0.7f));
            Vector3 flat = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
            float droop = -sag * Mathf.Abs(Mathf.Sin(angle * 3f)) + Vector3.Dot(flat, lag) * 0.6f;
            return centre + flat * reach + Vector3.up * droop;
        }

        public static void DisableStringLights()
        {
            for (int i = 0; i < LightsBulbs; i++)
                DiscardPiece(ref lightsBulbs[i]);
            DestroyLine(ref lightsLine);
            DestroyParticles(ref lightsGlow);
            lightsPlaced = false;
            lightsSpin = 0f;
        }

        private static Mesh candyCaneRedMesh, candyCaneWhiteMesh;
        private static Piece candyCaneRed, candyCaneWhite;
        private static TrailRenderer candyCaneTrail, candyCaneHaze;
        private static ParticleSystem candyCaneSparkles;
        private static Vector3 candyCaneLastTip;
        private static float candyCaneShed;

        private const float CandyCaneShaft = 0.8f;
        private const float CandyCaneHook = 0.13f;
        private const float CandyCaneTube = 0.036f;

        public static void CandyCaneWand()
        {
            float dt = Time.deltaTime;
            float scale = Scale;
            var hand = ControllerUtilities.GetTrueLeftHand();

            Quaternion turn = Quaternion.LookRotation(-hand.right, hand.forward);
            float size = 0.34f * scale;
            Vector3 grip = hand.position - hand.forward * (0.07f * scale);

            if (HolidayMissing(candyCaneWhite))
            {
                candyCaneWhite = MakeShaped(CandyCaneWhiteMesh, Color.white);
                candyCaneWhite.Renderer.sharedMaterial.SetFloat("_ZWrite", 1f);
            }

            if (HolidayMissing(candyCaneRed))
            {
                candyCaneRed = MakeShaped(CandyCaneRedMesh, HolidayRed);
                candyCaneRed.Renderer.sharedMaterial.renderQueue = DecalQueue;
                candyCaneRed.Renderer.sharedMaterial.SetFloat("_ZWrite", 1f);
            }

            HolidayPlace(candyCaneWhite, grip, turn, Vector3.one * size);
            SetColor(candyCaneWhite, new Color(1f, 0.97f, 0.95f));
            HolidayPlace(candyCaneRed, grip, turn, Vector3.one * size);
            SetColor(candyCaneRed, HolidayRed);

            Vector3 tip = grip + turn * (new Vector3(-CandyCaneHook, CandyCaneShaft + CandyCaneHook + CandyCaneTube, 0f) * size);

            if (candyCaneHaze == null)
            {
                candyCaneHaze = CandyCaneMakeTrail("Eclipse_CandyCaneHaze", 2.4f);
                candyCaneHaze.startColor = new Color(1f, 0.75f, 0.8f, 0.3f);
                candyCaneHaze.endColor = new Color(1f, 0.6f, 0.7f, 0f);
                candyCaneHaze.transform.position = tip;
            }

            if (candyCaneTrail == null)
            {
                candyCaneTrail = CandyCaneMakeTrail("Eclipse_CandyCaneTrail", 2.4f);
                Gradient stripes = new Gradient { mode = GradientMode.Fixed };
                GradientColorKey[] colors = new GradientColorKey[8];
                for (int i = 0; i < colors.Length; i++)
                    colors[i] = new GradientColorKey(i % 2 == 0 ? new Color(1f, 0.15f, 0.2f) : Color.white, (i + 1f) / colors.Length);
                stripes.SetKeys(colors, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.5f), new GradientAlphaKey(0f, 1f) });
                candyCaneTrail.colorGradient = stripes;
                candyCaneTrail.transform.position = tip;
                candyCaneLastTip = tip;
            }

            if (candyCaneSparkles == null)
                candyCaneSparkles = HolidayGlitter("Eclipse_CandyCaneSparkles", 160, SkySoft, 0.05f);

            bool drawing = leftGrab;
            candyCaneTrail.transform.position = tip;
            candyCaneHaze.transform.position = tip;
            candyCaneTrail.emitting = drawing;
            candyCaneHaze.emitting = drawing;
            candyCaneTrail.widthMultiplier = 0.03f * scale;
            candyCaneHaze.widthMultiplier = 0.085f * scale;

            float moved = (tip - candyCaneLastTip).magnitude;
            candyCaneLastTip = tip;
            if (!drawing)
                return;

            candyCaneShed += (8f + moved / Mathf.Max(dt, 0.001f) / scale * 18f) * dt;
            if (candyCaneShed > 6f)
                candyCaneShed = 6f;

            for (; candyCaneShed >= 1f; candyCaneShed -= 1f)
            {
                Color sparkle = Random.value < 0.5f ? new Color(1f, 0.25f, 0.3f, 0.9f) : new Color(1f, 1f, 1f, 0.9f);
                HolidayEmit(candyCaneSparkles, tip + Random.insideUnitSphere * (0.02f * scale), Random.insideUnitSphere * (0.12f * scale),
                    Random.Range(0.012f, 0.026f) * scale, Random.Range(0.5f, 1.1f), sparkle);
            }
        }

        private static TrailRenderer CandyCaneMakeTrail(string name, float time)
        {
            TrailRenderer trail = new GameObject(name).AddComponent<TrailRenderer>();
            trail.material = VertexColored;
            trail.time = time;
            trail.minVertexDistance = 0.01f;
            trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0.35f);
            trail.emitting = false;
            trail.numCapVertices = 2;
            return trail;
        }

        private static Mesh CandyCaneRedMesh
        {
            get
            {
                if (candyCaneRedMesh == null)
                    CandyCaneBuild();
                return candyCaneRedMesh;
            }
        }

        private static Mesh CandyCaneWhiteMesh
        {
            get
            {
                if (candyCaneWhiteMesh == null)
                    CandyCaneBuild();
                return candyCaneWhiteMesh;
            }
        }

        private static void CandyCaneBuild()
        {
            const int shaftSteps = 16;
            const int hookSteps = 16;
            const int sides = 14;
            int count = shaftSteps + hookSteps + 1;
            Vector3[] path = new Vector3[count];
            Vector3[] along = new Vector3[count];
            float[] distance = new float[count];

            for (int s = 0; s <= shaftSteps; s++)
            {
                path[s] = new Vector3(0f, CandyCaneShaft * s / shaftSteps, 0f);
                along[s] = Vector3.up;
            }

            for (int h = 1; h <= hookSteps; h++)
            {
                float a = Mathf.PI * h / hookSteps;
                path[shaftSteps + h] = new Vector3(-CandyCaneHook + CandyCaneHook * Mathf.Cos(a), CandyCaneShaft + CandyCaneHook * Mathf.Sin(a), 0f);
                along[shaftSteps + h] = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f);
            }

            for (int i = 1; i < count; i++)
                distance[i] = distance[i - 1] + Vector3.Distance(path[i - 1], path[i]);

            Vector3 side = Vector3.forward;
            Vector3[] rings = new Vector3[count * sides];
            for (int i = 0; i < count; i++)
            {
                Vector3 normal = Vector3.Cross(along[i], side).normalized;
                for (int k = 0; k < sides; k++)
                {
                    float a = k * Mathf.PI * 2f / sides;
                    rings[i * sides + k] = path[i] + (normal * Mathf.Cos(a) + side * Mathf.Sin(a)) * CandyCaneTube;
                }
            }

            List<Vector3> redVertices = new List<Vector3>();
            List<int> redTriangles = new List<int>();
            List<Vector3> whiteVertices = new List<Vector3>();
            List<int> whiteTriangles = new List<int>();

            for (int i = 0; i < count - 1; i++)
            {
                Vector3 middle = (path[i] + path[i + 1]) * 0.5f;
                float reach = (distance[i] + distance[i + 1]) * 0.5f;
                for (int k = 0; k < sides; k++)
                {
                    int next = (k + 1) % sides;
                    Vector3 v00 = rings[i * sides + k];
                    Vector3 v01 = rings[i * sides + next];
                    Vector3 v10 = rings[(i + 1) * sides + k];
                    Vector3 v11 = rings[(i + 1) * sides + next];
                    Vector3 outward = (v00 + v11) * 0.5f - middle;

                    bool red = ((int)Mathf.Floor(reach * 11f + (k + 0.5f) * 2f / sides) & 1) == 1;
                    List<Vector3> vertices = red ? redVertices : whiteVertices;
                    List<int> triangles = red ? redTriangles : whiteTriangles;
                    AddTriangle(vertices, triangles, v00, v10, v11, outward);
                    AddTriangle(vertices, triangles, v00, v11, v01, outward);
                }
            }

            AddToyDisc(whiteVertices, whiteTriangles, path[0], -along[0], CandyCaneTube, sides);
            AddToyDisc(whiteVertices, whiteTriangles, path[count - 1], along[count - 1], CandyCaneTube, sides);

            candyCaneRedMesh = FinishMesh("EclipseCandyCaneRed", redVertices, redTriangles);
            candyCaneWhiteMesh = FinishMesh("EclipseCandyCaneWhite", whiteVertices, whiteTriangles);
        }

        public static void DisableCandyCaneWand()
        {
            DiscardPiece(ref candyCaneRed);
            DiscardPiece(ref candyCaneWhite);
            if (candyCaneTrail != null)
                Object.Destroy(candyCaneTrail.gameObject);
            if (candyCaneHaze != null)
                Object.Destroy(candyCaneHaze.gameObject);
            candyCaneTrail = null;
            candyCaneHaze = null;
            DestroyParticles(ref candyCaneSparkles);
            candyCaneShed = 0f;
        }

        private const int TopperRays = 10;
        private static Mesh topperStarMesh;
        private static Piece topperStar, topperCore, topperGlow;
        private static readonly LineRenderer[] topperRays = new LineRenderer[TopperRays];
        private static ParticleSystem topperSparkles;
        private static float topperSpin, topperShed;

        public static void StarTopper()
        {
            float now = Time.time;
            float dt = Time.deltaTime;
            float scale = Scale;
            Vector3 eyes = Head.position;
            Vector3 at = eyes + Vector3.up * ((0.36f + Mathf.Sin(now * 1.4f) * 0.015f) * scale);

            topperSpin = (topperSpin + 28f * dt) % 360f;
            Quaternion turn = Quaternion.Euler(0f, topperSpin, 0f);
            Color gold = Color.Lerp(HolidayGold, new Color(1f, 0.92f, 0.55f), 0.5f + 0.5f * Mathf.Sin(now * 2.2f));

            Piece glow = SkyEnsureGlow(ref topperGlow);
            SkyPlaceGlow(glow, at, (0.42f + Mathf.Sin(now * 3f) * 0.03f) * scale, gold, 0.4f);

            if (HolidayMissing(topperStar))
            {
                topperStar = MakeShaped(TopperStarMesh, HolidayGold);
                topperStar.Renderer.sharedMaterial.renderQueue = DecalQueue;
            }

            if (HolidayMissing(topperCore))
            {
                topperCore = MakeShaped(TopperStarMesh, Color.white);
                topperCore.Renderer.sharedMaterial.renderQueue = DecalQueue + 1;
            }

            HolidayPlace(topperStar, at, turn, Vector3.one * (0.17f * scale));
            SetColor(topperStar, gold);
            HolidayPlace(topperCore, at, turn, new Vector3(0.09f, 0.09f, 0.2f) * scale);
            SetAlpha(topperCore, new Color(1f, 0.98f, 0.85f), 0.85f);

            Vector3 axis = (at - eyes).normalized;
            Vector3 u = Vector3.Cross(axis, Vector3.forward);
            if (u.sqrMagnitude < 0.01f)
                u = Vector3.Cross(axis, Vector3.right);
            u.Normalize();
            Vector3 v = Vector3.Cross(axis, u);

            for (int i = 0; i < TopperRays; i++)
            {
                if (topperRays[i] == null)
                {
                    topperRays[i] = MakeLine("Eclipse_StarTopperRay", 1f);
                    topperRays[i].widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
                }

                float a = i * Mathf.PI * 2f / TopperRays + now * 0.2f;
                Vector3 direction = u * Mathf.Cos(a) + v * Mathf.Sin(a);
                float length = ((i % 2 == 0 ? 0.2f : 0.13f) + 0.04f * Mathf.Sin(now * 2.3f + i * 1.7f)) * scale;
                LineRenderer ray = topperRays[i];
                ray.SetPosition(0, at + direction * (0.05f * scale));
                ray.SetPosition(1, at + direction * length);
                ray.widthMultiplier = 0.022f * scale;
                ray.startColor = WithAlpha(gold, 0.55f);
                ray.endColor = WithAlpha(gold, 0f);
            }

            if (topperSparkles == null)
                topperSparkles = HolidayGlitter("Eclipse_StarTopperSparkles", 60, SkySoft, 0.02f);

            topperShed += 5f * dt;
            for (; topperShed >= 1f; topperShed -= 1f)
                HolidayEmit(topperSparkles, at + Random.insideUnitSphere * (0.08f * scale), (Random.insideUnitSphere * 0.05f + Vector3.down * 0.06f) * scale,
                    Random.Range(0.012f, 0.025f) * scale, Random.Range(1f, 1.8f), WithAlpha(Color.Lerp(gold, Color.white, Random.value * 0.6f), 0.9f));
        }

        private static Mesh TopperStarMesh
        {
            get
            {
                if (topperStarMesh != null)
                    return topperStarMesh;

                List<Vector3> vertices = new List<Vector3>();
                List<int> triangles = new List<int>();
                Vector3 front = new Vector3(0f, 0f, 0.14f);
                Vector3 back = new Vector3(0f, 0f, -0.14f);
                for (int i = 0; i < 10; i++)
                {
                    float a = Mathf.PI * 0.5f + i * Mathf.PI / 5f;
                    float b = Mathf.PI * 0.5f + (i + 1) * Mathf.PI / 5f;
                    float ra = i % 2 == 0 ? 0.5f : 0.21f;
                    float rb = i % 2 == 0 ? 0.21f : 0.5f;
                    Vector3 p = new Vector3(Mathf.Cos(a) * ra, Mathf.Sin(a) * ra, 0f);
                    Vector3 q = new Vector3(Mathf.Cos(b) * rb, Mathf.Sin(b) * rb, 0f);
                    AddTriangle(vertices, triangles, front, p, q, (front + p + q) / 3f);
                    AddTriangle(vertices, triangles, back, p, q, (back + p + q) / 3f);
                }

                return topperStarMesh = FinishMesh("EclipseTopperStar", vertices, triangles);
            }
        }

        public static void DisableStarTopper()
        {
            DiscardPiece(ref topperStar);
            DiscardPiece(ref topperCore);
            DiscardPiece(ref topperGlow);
            for (int i = 0; i < TopperRays; i++)
                DestroyLine(ref topperRays[i]);
            DestroyParticles(ref topperSparkles);
            topperSpin = 0f;
            topperShed = 0f;
        }

        private const int SleighDeer = 4;
        private const int SleighTrailPoints = SkyCometPoints;
        private const float SleighCrossing = 24f;
        private static Mesh sleighMesh, sleighDeerMesh;
        private static Piece sleighBody, sleighNose;
        private static readonly Piece[] sleighDeer = new Piece[SleighDeer];
        private static LineRenderer sleighReins, sleighTrail;
        private static ParticleSystem sleighSparkles;
        private static readonly Vector3[] sleighReinPoints = new Vector3[SleighDeer + 1];
        private static readonly Vector3[] sleighTrailPoints = new Vector3[SleighTrailPoints];
        private static Vector3 sleighRise, sleighOver, sleighUp;
        private static float sleighStart = -100f, sleighNext = -1f, sleighDistance, sleighShed;

        public static void SleighRide()
        {
            SkyKeepFarClip();
            float now = Time.time;
            Vector3 head = Head.position;

            if (sleighSparkles == null)
                sleighSparkles = SkyParticles("Eclipse_SleighSparkles", 220, SkySoft, particles =>
                {
                    var fade = particles.colorOverLifetime;
                    fade.enabled = true;
                    fade.color = new ParticleSystem.MinMaxGradient(FadeInOut());
                });

            sleighSparkles.transform.position = head;

            if (sleighNext < 0f)
                sleighNext = now + 3f;

            if (now >= sleighNext)
            {
                sleighRise = SkyDirection(Random.Range(0f, 360f), 0f);
                float tilt = Random.Range(48f, 64f) * (Random.value < 0.5f ? 1f : -1f);
                sleighOver = Quaternion.AngleAxis(tilt, sleighRise) * Vector3.up;
                sleighUp = Vector3.Cross(sleighRise, sleighOver).normalized;
                if (sleighUp.y < 0f)
                    sleighUp = -sleighUp;
                sleighDistance = Random.Range(190f, 220f);
                sleighStart = now;
                sleighNext = now + SleighCrossing + Random.Range(45f, 70f);
                HolidaySound(HolidayDing, false, 0.05f);
            }

            float progress = (now - sleighStart) / SleighCrossing;
            bool flying = progress < 1f;
            SkyShow(sleighBody, flying);
            SkyShow(sleighNose, flying);
            for (int i = 0; i < SleighDeer; i++)
                SkyShow(sleighDeer[i], flying);
            if (sleighReins != null)
                sleighReins.enabled = flying;
            if (sleighTrail != null)
                sleighTrail.enabled = flying;
            if (!flying)
                return;

            float angle = Mathf.Lerp(-0.12f, Mathf.PI + 0.12f, progress);
            float fade = Mathf.Clamp01(Mathf.Min(progress, 1f - progress) * 12f);
            Color shadow = WithAlpha(Color.Lerp(new Color(0.06f, 0.05f, 0.1f), Accent, 0.12f), 0.92f * fade);
            float sleighSize = 15f;
            float deerSize = 10f;

            Vector3 heading = SkyArc(sleighOver, -sleighRise, angle);
            Vector3 at = head + SkyArc(sleighRise, sleighOver, angle) * sleighDistance + sleighUp * (Mathf.Sin(now * 1.6f) * 0.6f);
            Quaternion facing = Quaternion.LookRotation(heading, sleighUp);

            Piece body = SleighEnsure(ref sleighBody, SleighMesh);
            SkyPlace(body, at, facing, Vector3.one * sleighSize);
            SetColor(body, shadow);

            sleighReinPoints[0] = at + facing * (new Vector3(0f, 0.34f, 0.42f) * sleighSize);
            for (int i = 0; i < SleighDeer; i++)
            {
                float ahead = angle + (16f + 10.5f * i) / sleighDistance;
                Vector3 deerHeading = SkyArc(sleighOver, -sleighRise, ahead);
                Quaternion deerFacing = Quaternion.LookRotation(deerHeading, sleighUp);
                Vector3 deerAt = head + SkyArc(sleighRise, sleighOver, ahead) * sleighDistance + sleighUp * (Mathf.Sin(now * 5.5f + i * 1.4f) * 0.9f + 1.5f);

                Piece deer = SleighEnsure(ref sleighDeer[i], SleighDeerMesh);
                SkyPlace(deer, deerAt, deerFacing * Quaternion.Euler(Mathf.Sin(now * 5.5f + i * 1.4f) * 4f, 0f, 0f), Vector3.one * deerSize);
                SetColor(deer, shadow);
                sleighReinPoints[i + 1] = deerAt + deerFacing * (new Vector3(0f, 0.55f, 0.12f) * deerSize);

                if (i == SleighDeer - 1)
                {
                    Vector3 nose = deerAt + deerFacing * (new Vector3(0f, 0.86f, 0.58f) * deerSize);
                    SkyPlaceGlow(SkyEnsureGlow(ref sleighNose), nose, 3.2f + Mathf.Sin(now * 7f) * 0.5f, new Color(1f, 0.15f, 0.1f), (0.65f + 0.35f * Mathf.Sin(now * 4f)) * fade);
                }
            }

            if (sleighReins == null)
            {
                sleighReins = MakeLine("Eclipse_SleighReins", 0.3f);
                sleighReins.positionCount = SleighDeer + 1;
            }

            sleighReins.SetPositions(sleighReinPoints);
            sleighReins.startWidth = sleighReins.endWidth = 0.3f;
            sleighReins.startColor = sleighReins.endColor = shadow;

            Vector3 runners = sleighUp * (0.05f * sleighSize);
            for (int i = 0; i < SleighTrailPoints; i++)
                sleighTrailPoints[i] = head + SkyArc(sleighRise, sleighOver, angle - (0.04f + i * 0.007f)) * sleighDistance + runners;

            if (sleighTrail == null)
                sleighTrail = SkyMakeTail("Eclipse_SleighTrail");
            sleighTrail.SetPositions(sleighTrailPoints);
            sleighTrail.widthMultiplier = 3.2f + Mathf.Sin(now * 9f) * 0.4f;
            sleighTrail.startColor = WithAlpha(Color.Lerp(HolidayGold, Color.white, 0.4f), 0.8f * fade);
            sleighTrail.endColor = WithAlpha(HolidayGold, 0f);

            sleighShed += 40f * Time.deltaTime;
            for (; sleighShed >= 1f; sleighShed -= 1f)
            {
                float pick = Random.value;
                Color sparkle = pick < 0.5f ? HolidayGold : pick < 0.8f ? Color.white : HolidayRed;
                sleighSparkles.Emit(new ParticleSystem.EmitParams
                {
                    position = at - head - heading * Random.Range(6f, 30f) + runners + Random.insideUnitSphere * 2.5f,
                    velocity = Random.insideUnitSphere * 1.5f - sleighUp * Random.Range(0.5f, 2f),
                    startSize = Random.Range(1.2f, 3f),
                    startLifetime = Random.Range(1.2f, 2.6f),
                    startColor = WithAlpha(sparkle, 0.85f * fade)
                }, 1);
            }
        }

        public static void DisableSleighRide()
        {
            SkyReleaseFarClip();
            DiscardPiece(ref sleighBody);
            DiscardPiece(ref sleighNose);
            for (int i = 0; i < SleighDeer; i++)
                DiscardPiece(ref sleighDeer[i]);
            DestroyLine(ref sleighReins);
            DestroyLine(ref sleighTrail);
            DestroyParticles(ref sleighSparkles);
            sleighStart = -100f;
            sleighNext = -1f;
            sleighShed = 0f;
        }

        private static Piece SleighEnsure(ref Piece piece, Mesh mesh)
        {
            if (HolidayMissing(piece))
            {
                SkyEnsure(ref piece, PrimitiveType.Quad, SkySolidQueue, true);
                piece.Object.GetComponent<MeshFilter>().sharedMesh = mesh;
            }

            return piece;
        }

        private static Vector3 SleighPoint(Vector2 point) => new Vector3(0f, point.y, point.x);

        private static void SleighPolygon(List<Vector3> vertices, List<int> triangles, Vector2 centre, Vector2[] points)
        {
            for (int i = 0; i < points.Length; i++)
                AddSheet(vertices, triangles, SleighPoint(centre), SleighPoint(points[i]), SleighPoint(points[(i + 1) % points.Length]));
        }

        private static void SleighBlob(List<Vector3> vertices, List<int> triangles, Vector2 centre, float across, float high)
        {
            const int slices = 14;
            for (int i = 0; i < slices; i++)
            {
                float a = i * Mathf.PI * 2f / slices;
                float b = (i + 1) * Mathf.PI * 2f / slices;
                AddSheet(vertices, triangles, SleighPoint(centre),
                    SleighPoint(centre + new Vector2(Mathf.Cos(a) * across, Mathf.Sin(a) * high)),
                    SleighPoint(centre + new Vector2(Mathf.Cos(b) * across, Mathf.Sin(b) * high)));
            }
        }

        private static void SleighStrip(List<Vector3> vertices, List<int> triangles, float width, params Vector2[] path)
        {
            for (int i = 0; i < path.Length - 1; i++)
            {
                Vector2 from = path[i];
                Vector2 to = path[i + 1];
                Vector2 step = to - from;
                Vector2 side = new Vector2(-step.y, step.x).normalized * (width * 0.5f);
                Vector3 a = SleighPoint(from - side);
                Vector3 b = SleighPoint(from + side);
                Vector3 c = SleighPoint(to + side);
                Vector3 d = SleighPoint(to - side);
                AddSheet(vertices, triangles, a, b, c);
                AddSheet(vertices, triangles, a, c, d);
                SleighBlob(vertices, triangles, to, width * 0.5f, width * 0.5f);
            }
        }

        private static Mesh SleighMesh
        {
            get
            {
                if (sleighMesh != null)
                    return sleighMesh;

                List<Vector3> vertices = new List<Vector3>();
                List<int> triangles = new List<int>();
                SleighPolygon(vertices, triangles, new Vector2(-0.08f, 0.24f), new[]
                {
                    new Vector2(-0.46f, 0.12f), new Vector2(0.24f, 0.12f), new Vector2(0.36f, 0.2f), new Vector2(0.42f, 0.33f),
                    new Vector2(0.3f, 0.3f), new Vector2(0.1f, 0.25f), new Vector2(-0.28f, 0.27f), new Vector2(-0.4f, 0.5f), new Vector2(-0.5f, 0.47f)
                });
                SleighStrip(vertices, triangles, 0.035f, new Vector2(-0.52f, 0.02f), new Vector2(0.36f, 0.02f), new Vector2(0.5f, 0.07f), new Vector2(0.54f, 0.16f), new Vector2(0.48f, 0.22f));
                SleighStrip(vertices, triangles, 0.03f, new Vector2(-0.3f, 0.02f), new Vector2(-0.3f, 0.13f));
                SleighStrip(vertices, triangles, 0.03f, new Vector2(0.16f, 0.02f), new Vector2(0.16f, 0.13f));
                SleighBlob(vertices, triangles, new Vector2(-0.26f, 0.4f), 0.15f, 0.15f);
                SleighBlob(vertices, triangles, new Vector2(-0.02f, 0.4f), 0.11f, 0.13f);
                SleighBlob(vertices, triangles, new Vector2(-0.01f, 0.58f), 0.065f, 0.065f);
                SleighPolygon(vertices, triangles, new Vector2(-0.03f, 0.66f), new[] { new Vector2(-0.07f, 0.62f), new Vector2(0.05f, 0.62f), new Vector2(-0.1f, 0.74f) });
                SleighBlob(vertices, triangles, new Vector2(-0.12f, 0.74f), 0.022f, 0.022f);
                return sleighMesh = FinishMesh("EclipseSleigh", vertices, triangles);
            }
        }

        private static Mesh SleighDeerMesh
        {
            get
            {
                if (sleighDeerMesh != null)
                    return sleighDeerMesh;

                List<Vector3> vertices = new List<Vector3>();
                List<int> triangles = new List<int>();
                SleighBlob(vertices, triangles, new Vector2(0f, 0.55f), 0.32f, 0.14f);
                SleighStrip(vertices, triangles, 0.1f, new Vector2(0.24f, 0.6f), new Vector2(0.38f, 0.8f));
                SleighBlob(vertices, triangles, new Vector2(0.46f, 0.84f), 0.11f, 0.06f);
                SleighStrip(vertices, triangles, 0.045f, new Vector2(0.2f, 0.48f), new Vector2(0.36f, 0.34f), new Vector2(0.46f, 0.24f));
                SleighStrip(vertices, triangles, 0.045f, new Vector2(0.12f, 0.46f), new Vector2(0.28f, 0.28f));
                SleighStrip(vertices, triangles, 0.045f, new Vector2(-0.2f, 0.48f), new Vector2(-0.38f, 0.38f), new Vector2(-0.52f, 0.32f));
                SleighStrip(vertices, triangles, 0.045f, new Vector2(-0.26f, 0.47f), new Vector2(-0.44f, 0.32f));
                SleighStrip(vertices, triangles, 0.026f, new Vector2(0.42f, 0.9f), new Vector2(0.36f, 1.06f), new Vector2(0.28f, 1.16f));
                SleighStrip(vertices, triangles, 0.022f, new Vector2(0.37f, 1.03f), new Vector2(0.46f, 1.12f));
                SleighStrip(vertices, triangles, 0.026f, new Vector2(0.47f, 0.9f), new Vector2(0.46f, 1.08f), new Vector2(0.52f, 1.18f));
                SleighStrip(vertices, triangles, 0.03f, new Vector2(0.4f, 0.86f), new Vector2(0.34f, 0.92f));
                SleighBlob(vertices, triangles, new Vector2(-0.33f, 0.64f), 0.05f, 0.035f);
                return sleighDeerMesh = FinishMesh("EclipseSleighDeer", vertices, triangles);
            }
        }

        private const int JingleBells = 4;
        private static Mesh jingleBellMesh;
        private static readonly Piece[] jingleBells = new Piece[JingleBells];
        private static readonly Piece[] jingleClappers = new Piece[JingleBells];
        private static readonly LineRenderer[] jingleBands = new LineRenderer[2];
        private static readonly Vector3[] jingleSwing = new Vector3[2];
        private static readonly Vector3[] jingleLast = new Vector3[2];
        private static readonly float[] jingleNext = new float[2];
        private static ParticleSystem jingleSparkles;
        private static int jingleCount;
        private static bool jingleStarted;

        public static void JingleHands()
        {
            float now = Time.time;
            float dt = Mathf.Max(Time.deltaTime, 0.001f);
            float scale = Scale;
            Vector3 body = BodyPosition;

            if (jingleSparkles == null)
                jingleSparkles = HolidayGlitter("Eclipse_JingleSparkles", 200, SkySoft, 0.15f);

            for (int h = 0; h < 2; h++)
            {
                bool left = h == 0;
                var hand = left ? ControllerUtilities.GetTrueLeftHand() : ControllerUtilities.GetTrueRightHand();
                Vector3 wrist = hand.position - hand.forward * (0.075f * scale);
                Vector3 relative = wrist - body;

                if (!jingleStarted)
                    jingleLast[h] = relative;

                Vector3 velocity = (relative - jingleLast[h]) / dt;
                jingleLast[h] = relative;
                float speed = velocity.magnitude / scale;

                Vector3 target = Vector3.ClampMagnitude(-velocity / scale * 0.18f, 1.3f);
                jingleSwing[h] = Vector3.Lerp(jingleSwing[h], target, 1f - Mathf.Exp(-9f * dt));

                if (jingleBands[h] == null)
                    jingleBands[h] = MakeRing(left ? "Eclipse_JingleBandLeft" : "Eclipse_JingleBandRight");
                PlaceRing(jingleBands[h], wrist, hand.forward, 0.038f * scale, 0.012f * scale, HolidayRed);

                for (int k = 0; k < 2; k++)
                {
                    int index = h * 2 + k;
                    float side = k == 0 ? -1f : 1f;
                    Vector3 attach = wrist - hand.up * (0.036f * scale) + hand.right * (side * 0.018f * scale);
                    float wobble = Mathf.Sin(now * 7f + index * 1.9f) * 0.08f;
                    Vector3 hang = (Vector3.down + jingleSwing[h] + hand.right * (side * (0.15f + wobble))).normalized;
                    float length = 0.03f * scale;
                    Vector3 mouth = attach + hang * length;

                    if (HolidayMissing(jingleBells[index]))
                        jingleBells[index] = MakeShaped(JingleBellMesh, HolidayGold);
                    HolidayPlace(jingleBells[index], mouth, Quaternion.FromToRotation(Vector3.up, -hang), Vector3.one * length);
                    SetColor(jingleBells[index], k == 0 ? HolidayGold : Color.Lerp(HolidaySilver, HolidayGold, 0.25f));

                    Piece clapper = Ensure(ref jingleClappers[index], PrimitiveType.Sphere, Color.white);
                    Vector3 knock = Vector3.ClampMagnitude(jingleSwing[h], 1f) * (0.004f * scale);
                    HolidayPlace(clapper, mouth + hang * (0.004f * scale) - knock, Quaternion.identity, Vector3.one * (0.011f * scale));
                    SetColor(clapper, new Color(0.55f, 0.4f, 0.15f));
                }

                if (speed > 2.3f && now >= jingleNext[h])
                {
                    jingleNext[h] = now + 0.13f;
                    float volume = Mathf.Clamp(0.04f + (speed - 2.3f) * 0.02f, 0.04f, 0.12f);
                    HolidaySound(jingleCount++ % 2 == 0 ? HolidayDing : HolidayChime, left, volume);
                    HolidayBuzz(left, 0.08f, 0.02f);

                    Vector3 from = wrist - hand.up * (0.06f * scale);
                    for (int s = 0; s < 5; s++)
                        HolidayEmit(jingleSparkles, from + Random.insideUnitSphere * (0.03f * scale),
                            (Random.insideUnitSphere * 0.35f - velocity / scale * 0.08f) * scale,
                            Random.Range(0.01f, 0.022f) * scale, Random.Range(0.4f, 0.9f),
                            WithAlpha(Color.Lerp(HolidayGold, Color.white, Random.value * 0.6f), 0.95f));
                }
            }

            jingleStarted = true;
        }

        private static Mesh JingleBellMesh
        {
            get
            {
                if (jingleBellMesh != null)
                    return jingleBellMesh;

                List<Vector3> vertices = new List<Vector3>();
                List<int> triangles = new List<int>();
                AddLathe(vertices, triangles, new[]
                {
                    new Vector2(0.58f, 0f), new Vector2(0.52f, 0.1f), new Vector2(0.42f, 0.3f), new Vector2(0.38f, 0.58f),
                    new Vector2(0.3f, 0.84f), new Vector2(0.15f, 0.97f), new Vector2(0f, 1f)
                }, 18);
                AddToyDisc(vertices, triangles, new Vector3(0f, 0.02f, 0f), Vector3.down, 0.56f, 18);
                return jingleBellMesh = FinishMesh("EclipseJingleBell", vertices, triangles);
            }
        }

        public static void DisableJingleHands()
        {
            for (int i = 0; i < JingleBells; i++)
            {
                DiscardPiece(ref jingleBells[i]);
                DiscardPiece(ref jingleClappers[i]);
            }

            for (int h = 0; h < 2; h++)
            {
                DestroyLine(ref jingleBands[h]);
                jingleSwing[h] = Vector3.zero;
                jingleNext[h] = 0f;
            }

            DestroyParticles(ref jingleSparkles);
            jingleStarted = false;
            jingleCount = 0;
        }

        private static TextMeshPro holidayCountdownText;
        private static long holidayCountdownShown = long.MinValue;
        private static float holidayCountdownNext;
        private static readonly System.Text.StringBuilder holidayCountdownBuilder = new System.Text.StringBuilder(160);

        public static void HolidayCountdown()
        {
            if (holidayCountdownText == null)
            {
                holidayCountdownText = MakeWristText("Eclipse_HolidayCountdown", Color.white);
                holidayCountdownShown = long.MinValue;
                holidayCountdownNext = 0f;
            }

            PlaceOnWrist(holidayCountdownText, 1.76f);
            if (Time.unscaledTime < holidayCountdownNext)
                return;
            holidayCountdownNext = Time.unscaledTime + 1f;
            holidayCountdownText.color = Color.Lerp(Color.white, Accent, 0.25f);

            System.DateTime now = System.DateTime.Now;
            long minute = now.Ticks / System.TimeSpan.TicksPerMinute;
            if (minute == holidayCountdownShown)
                return;
            holidayCountdownShown = minute;

            System.DateTime christmas = new System.DateTime(now.Year, 12, 25);
            System.DateTime newYear = new System.DateTime(now.Year + 1, 1, 1);
            System.Text.StringBuilder built = holidayCountdownBuilder;
            built.Length = 0;

            if (now.Month == 1 && now.Day == 1)
                built.Append("<color=#FFD24A>Happy New Year!</color>\n");

            if (now.Month == 12 && now.Day == 25)
                built.Append("<color=#FF5A5A>Merry Christmas!</color>\n");
            else if (now < christmas)
            {
                built.Append("<color=#FF5A5A>Christmas</color> in ");
                HolidayCountdownSpan(built, christmas.Ticks / System.TimeSpan.TicksPerMinute - minute);
                built.Append('\n');
            }

            built.Append("<size=80%><color=#7FE0A0>New Year</color> in ");
            HolidayCountdownSpan(built, newYear.Ticks / System.TimeSpan.TicksPerMinute - minute);
            built.Append("</size>");
            holidayCountdownText.text = built.ToString();
        }

        private static void HolidayCountdownSpan(System.Text.StringBuilder built, long minutes)
        {
            if (minutes < 0)
                minutes = 0;
            long days = minutes / (60 * 24);
            long hours = minutes / 60 % 24;
            long left = minutes % 60;
            if (days > 0)
                built.Append(days).Append("d ");
            if (days > 0 || hours > 0)
                built.Append(hours).Append("h ");
            built.Append(left).Append('m');
        }

        public static void DisableHolidayCountdown()
        {
            DestroyText(ref holidayCountdownText);
            holidayCountdownShown = long.MinValue;
            holidayCountdownNext = 0f;
        }

        private sealed class OrnamentFlight
        {
            public Piece Ball, Cap, Shine;
            public Vector3 At, Velocity, Axis;
            public float Thrown, Spin;
            public bool Flying;
            public Color Tint;
        }

        private const int OrnamentMost = 6;
        private const float OrnamentSize = 0.07f;
        private static readonly OrnamentFlight[] ornamentFlights = new OrnamentFlight[OrnamentMost];
        private static readonly OrnamentFlight ornamentInHand = new OrnamentFlight();
        private static ParticleSystem ornamentShards, ornamentGlints;
        private static Vector3 ornamentLastHand;
        private static float ornamentReadyAt;
        private static int ornamentNextColor;
        private static bool ornamentHeld = true, ornamentTracking;

        private static readonly Color[] OrnamentColors =
        {
            new Color(0.9f, 0.1f, 0.15f), new Color(1f, 0.78f, 0.22f), new Color(0.1f, 0.68f, 0.32f),
            new Color(0.22f, 0.5f, 1f), new Color(0.88f, 0.9f, 0.98f), new Color(0.75f, 0.3f, 0.95f)
        };

        public static void EnableOrnamentToss()
        {
            ornamentHeld = true;
            ornamentTracking = false;
        }

        public static void OrnamentToss()
        {
            float now = Time.time;
            float dt = Mathf.Max(Time.deltaTime, 0.001f);
            float scale = Scale;
            var hand = ControllerUtilities.GetTrueRightHand();

            if (!ornamentTracking)
            {
                ornamentLastHand = hand.position;
                ornamentTracking = true;
            }

            Vector3 handVelocity = (hand.position - ornamentLastHand) / dt;
            ornamentLastHand = hand.position;

            if (ornamentShards == null)
            {
                int shardLayers = GTPlayer.Instance.locomotionEnabledLayers;
                ornamentShards = HolidayGlitter("Eclipse_OrnamentShards", 400, null, 1f);
                var main = ornamentShards.main;
                main.startRotation3D = true;
                var collision = ornamentShards.collision;
                collision.enabled = true;
                collision.type = ParticleSystemCollisionType.World;
                collision.mode = ParticleSystemCollisionMode.Collision3D;
                collision.collidesWith = shardLayers;
                collision.bounce = 0.3f;
                collision.dampen = 0.35f;
                collision.lifetimeLoss = 0f;
                collision.enableDynamicColliders = false;
                collision.quality = ParticleSystemCollisionQuality.Medium;
            }

            if (ornamentGlints == null)
                ornamentGlints = HolidayGlitter("Eclipse_OrnamentGlints", 200, SkySoft, 0.1f);

            Color nextTint = OrnamentColors[ornamentNextColor % OrnamentColors.Length];
            bool ready = now >= ornamentReadyAt;

            if (Pressed(rightPrimary, ref ornamentHeld) && ready)
            {
                OrnamentFlight flight = OrnamentFree(now);
                float speed = handVelocity.magnitude;
                flight.Velocity = speed > 1.5f * scale
                    ? Vector3.ClampMagnitude(handVelocity * 1.15f, 12f * scale)
                    : (hand.forward * 4.5f + Vector3.up * 1.4f) * scale;
                flight.At = hand.position + hand.forward * (0.08f * scale);
                flight.Axis = Random.onUnitSphere;
                flight.Spin = 0f;
                flight.Thrown = now;
                flight.Tint = nextTint;
                flight.Flying = true;
                OrnamentShow(flight, true);

                ornamentNextColor++;
                ornamentReadyAt = now + 0.3f;
                ready = false;
                HolidayBuzz(false, 0.2f, 0.03f);
            }

            OrnamentEnsure(ornamentInHand);
            OrnamentShow(ornamentInHand, ready);
            if (ready)
            {
                float pop = Mathf.Clamp01((now - ornamentReadyAt) / 0.2f);
                Vector3 held = hand.position + hand.forward * (0.07f * scale) - hand.up * (0.02f * scale);
                OrnamentDraw(ornamentInHand, held, hand.rotation, OrnamentSize * scale * pop, OrnamentColors[ornamentNextColor % OrnamentColors.Length]);
            }

            int layers = GTPlayer.Instance.locomotionEnabledLayers;
            Vector3 gravity = Physics.gravity * (0.85f * scale);
            float radius = OrnamentSize * 0.5f * scale;

            for (int i = 0; i < OrnamentMost; i++)
            {
                OrnamentFlight flight = ornamentFlights[i];
                if (flight == null || !flight.Flying)
                    continue;

                OrnamentEnsure(flight);
                if (now - flight.Thrown > 6f)
                {
                    OrnamentShatter(flight, flight.At, Vector3.up, scale);
                    continue;
                }

                flight.Velocity += gravity * dt;
                Vector3 move = flight.Velocity * dt;
                float distance = move.magnitude;
                if (distance > 0f && Physics.Raycast(flight.At, move / distance, out RaycastHit hit, distance + radius, layers, QueryTriggerInteraction.Ignore))
                {
                    OrnamentShatter(flight, hit.point + hit.normal * (0.02f * scale), hit.normal, scale);
                    continue;
                }

                flight.At += move;
                flight.Spin = (flight.Spin + 540f * dt) % 360f;
                OrnamentDraw(flight, flight.At, Quaternion.AngleAxis(flight.Spin, flight.Axis), OrnamentSize * scale, flight.Tint);
            }
        }

        private static OrnamentFlight OrnamentFree(float now)
        {
            OrnamentFlight oldest = null;
            for (int i = 0; i < OrnamentMost; i++)
            {
                if (ornamentFlights[i] == null)
                    ornamentFlights[i] = new OrnamentFlight();

                OrnamentFlight flight = ornamentFlights[i];
                if (!flight.Flying)
                {
                    OrnamentEnsure(flight);
                    return flight;
                }

                if (oldest == null || flight.Thrown < oldest.Thrown)
                    oldest = flight;
            }

            OrnamentShatter(oldest, oldest.At, Vector3.up, Scale);
            OrnamentEnsure(oldest);
            return oldest;
        }

        private static void OrnamentEnsure(OrnamentFlight flight)
        {
            if (HolidayMissing(flight.Ball))
                flight.Ball = MakePiece(PrimitiveType.Sphere, Color.white, Vector3.one);
            if (HolidayMissing(flight.Cap))
                flight.Cap = HolidayDecal(PrimitiveType.Cylinder, HolidayGold);
            if (HolidayMissing(flight.Shine))
                flight.Shine = HolidayDecal(PrimitiveType.Sphere, Color.white);
        }

        private static void OrnamentShow(OrnamentFlight flight, bool shown)
        {
            ShowPiece(flight.Ball, shown);
            ShowPiece(flight.Cap, shown);
            ShowPiece(flight.Shine, shown);
        }

        private static void OrnamentDraw(OrnamentFlight flight, Vector3 at, Quaternion turn, float size, Color tint)
        {
            HolidayPlace(flight.Ball, at, turn, Vector3.one * size);
            SetAlpha(flight.Ball, tint, 0.93f);

            Vector3 up = turn * Vector3.up;
            HolidayPlace(flight.Cap, at + up * (0.52f * size), turn, new Vector3(0.3f, 0.07f, 0.3f) * size);
            SetColor(flight.Cap, HolidayGold);

            Vector3 toEyes = Head.position - at;
            Vector3 shine = toEyes.sqrMagnitude > 0.0001f ? toEyes.normalized : Vector3.up;
            HolidayPlace(flight.Shine, at + (shine * 0.36f + Vector3.up * 0.18f) * size, Quaternion.identity, Vector3.one * (0.2f * size));
            SetAlpha(flight.Shine, Color.white, 0.7f);
        }

        private static void OrnamentShatter(OrnamentFlight flight, Vector3 at, Vector3 normal, float scale)
        {
            flight.Flying = false;
            OrnamentShow(flight, false);

            Vector3 bounce = Vector3.Reflect(flight.Velocity, normal) * 0.12f;
            for (int i = 0; ornamentShards != null && i < 30; i++)
            {
                Color shard = i % 4 == 0 ? Color.white : i % 4 == 1 ? Color.Lerp(flight.Tint, Color.white, 0.4f) : flight.Tint;
                ParticleSystem.EmitParams piece = new ParticleSystem.EmitParams
                {
                    position = at + Random.insideUnitSphere * (0.02f * scale),
                    velocity = bounce + (normal * Random.Range(0.6f, 2f) + Random.insideUnitSphere * 1.6f) * scale,
                    startSize = Random.Range(0.008f, 0.022f) * scale,
                    startLifetime = Random.Range(1.1f, 2f),
                    startColor = WithAlpha(shard, 0.95f),
                    rotation3D = new Vector3(Random.Range(0f, 360f), Random.Range(0f, 360f), Random.Range(0f, 360f))
                };
                ornamentShards.Emit(piece, 1);
            }

            for (int i = 0; i < 14; i++)
                HolidayEmit(ornamentGlints, at + Random.insideUnitSphere * (0.05f * scale), (normal * 0.4f + Random.insideUnitSphere * 0.6f) * scale,
                    Random.Range(0.015f, 0.035f) * scale, Random.Range(0.4f, 0.9f), WithAlpha(Color.Lerp(flight.Tint, Color.white, 0.6f), 0.9f));

            float heard = Mathf.Clamp01(1f - Vector3.Distance(at, Head.position) / (15f * scale));
            if (heard > 0.05f)
                HolidaySound(HolidayChime, false, 0.3f * heard);
        }

        public static void DisableOrnamentToss()
        {
            for (int i = 0; i < OrnamentMost; i++)
            {
                OrnamentFlight flight = ornamentFlights[i];
                if (flight == null)
                    continue;

                DiscardPiece(ref flight.Ball);
                DiscardPiece(ref flight.Cap);
                DiscardPiece(ref flight.Shine);
                flight.Flying = false;
                ornamentFlights[i] = null;
            }

            DiscardPiece(ref ornamentInHand.Ball);
            DiscardPiece(ref ornamentInHand.Cap);
            DiscardPiece(ref ornamentInHand.Shine);
            DestroyParticles(ref ornamentShards);
            DestroyParticles(ref ornamentGlints);
            ornamentHeld = true;
            ornamentTracking = false;
            ornamentReadyAt = 0f;
            ornamentNextColor = 0;
        }
    }
}
