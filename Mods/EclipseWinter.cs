/*
 * Eclipse Menu  Mods/EclipseWinter.cs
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
using UnityEngine;
using static Eclipse.Menu.Main;
using static Eclipse.Mods.Custom;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Eclipse.Mods
{
    public static partial class EclipseMods
    {
        private static readonly Color WinterSnow = new Color(0.95f, 0.97f, 1f, 1f);
        private static readonly Color WinterIce = new Color(0.72f, 0.9f, 1f, 1f);
        private static readonly Color WinterCoal = new Color(0.07f, 0.07f, 0.09f, 1f);

        private static Gradient WinterFadeOut()
        {
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
            return gradient;
        }

        private static ParticleSystem MakeWinterEmitter(string name, int maxParticles, float gravity, float growth = 1f)
        {
            ParticleSystem system = MakeParticles(name, null, particles =>
            {
                var main = particles.main;
                main.loop = true;
                main.gravityModifier = gravity;
                main.maxParticles = maxParticles;
                main.scalingMode = ParticleSystemScalingMode.Local;

                var emission = particles.emission;
                emission.enabled = false;

                var fade = particles.colorOverLifetime;
                fade.enabled = true;
                fade.color = new ParticleSystem.MinMaxGradient(WinterFadeOut());

                var grow = particles.sizeOverLifetime;
                grow.enabled = growth != 1f;
                grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, growth));
            });

            system.transform.position = Vector3.zero;
            system.transform.localScale = Vector3.one;
            return system;
        }

        private static ParticleSystem snowfallSystem;

        public static void Snowfall()
        {
            if (snowfallSystem == null)
            {
                int layers = GTPlayer.Instance.locomotionEnabledLayers;
                snowfallSystem = MakeParticles("Eclipse_Snowfall", null, particles =>
                {
                    var main = particles.main;
                    main.loop = true;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(10f, 14f);
                    main.startSpeed = 0f;
                    main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.055f);
                    main.startColor = new ParticleSystem.MinMaxGradient(WinterSnow, new Color(0.82f, 0.9f, 1f, 1f));
                    main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                    main.gravityModifier = 0.05f;
                    main.maxParticles = 700;

                    var emission = particles.emission;
                    emission.rateOverTime = 55f;

                    var shape = particles.shape;
                    shape.shapeType = ParticleSystemShapeType.Box;
                    shape.scale = new Vector3(26f, 1f, 26f);

                    var limit = particles.limitVelocityOverLifetime;
                    limit.enabled = true;
                    limit.limit = new ParticleSystem.MinMaxCurve(1.1f);
                    limit.dampen = 0.4f;

                    var noise = particles.noise;
                    noise.enabled = true;
                    noise.strength = new ParticleSystem.MinMaxCurve(0.35f);
                    noise.frequency = 0.3f;
                    noise.scrollSpeed = 0.15f;
                    noise.quality = ParticleSystemNoiseQuality.Low;

                    var collision = particles.collision;
                    collision.enabled = true;
                    collision.type = ParticleSystemCollisionType.World;
                    collision.mode = ParticleSystemCollisionMode.Collision3D;
                    collision.collidesWith = layers;
                    collision.quality = ParticleSystemCollisionQuality.Medium;
                    collision.dampen = 1f;
                    collision.bounce = 0f;
                    collision.lifetimeLoss = 0f;
                    collision.enableDynamicColliders = false;

                    var fade = particles.colorOverLifetime;
                    fade.enabled = true;
                    fade.color = new ParticleSystem.MinMaxGradient(FadeInOut());
                });
            }

            Follow(snowfallSystem, Head.position + Vector3.up * (9f * Scale));
        }

        public static void DisableSnowfall() => DestroyParticles(ref snowfallSystem);

        private const int SnowballMaxFlying = 12;
        private static readonly List<Piece> snowballFlying = new List<Piece>();
        private static readonly List<Piece> snowballSpare = new List<Piece>();
        private static ParticleSystem snowballPuffs;
        private static Vector3 snowballLastHand;
        private static bool snowballHeld = true;

        public static void EnableSnowballFight()
        {
            snowballHeld = true;
            snowballLastHand = ControllerUtilities.GetTrueRightHand().position;
        }

        public static void SnowballFight()
        {
            float now = Time.time;
            float dt = Time.deltaTime;
            float scale = Scale;
            var hand = ControllerUtilities.GetTrueRightHand();
            Vector3 handVelocity = (hand.position - snowballLastHand) / Mathf.Max(dt, 0.001f);
            snowballLastHand = hand.position;

            if (Pressed(rightTrigger > 0.5f, ref snowballHeld))
                SnowballThrow(hand.position, hand.forward, handVelocity, now, scale);

            if (snowballFlying.Count == 0)
                return;

            int layers = GTPlayer.Instance.locomotionEnabledLayers;
            Vector3 gravity = Vector3.down * (9.81f * scale);

            for (int i = snowballFlying.Count - 1; i >= 0; i--)
            {
                Piece ball = snowballFlying[i];
                if (!ball.Alive)
                {
                    snowballFlying.RemoveAt(i);
                    continue;
                }

                Transform body = ball.Object.transform;
                if (now - ball.Born > 6f)
                {
                    SnowballPark(i);
                    continue;
                }

                ball.Velocity += gravity * dt;
                Vector3 move = ball.Velocity * dt;
                float distance = move.magnitude;
                if (distance > 0f && Physics.Raycast(body.position, move / distance, out RaycastHit hit, distance + ball.Size * 0.5f, layers, QueryTriggerInteraction.Ignore))
                {
                    SnowballSplat(hit.point, hit.normal, ball.Velocity, scale);
                    SnowballPark(i);
                    continue;
                }

                body.position += move;
                body.Rotate(ball.Velocity.z * 40f * dt, 0f, -ball.Velocity.x * 40f * dt, Space.World);
            }
        }

        private static void SnowballThrow(Vector3 from, Vector3 aim, Vector3 handVelocity, float now, float scale)
        {
            if (snowballFlying.Count >= SnowballMaxFlying)
                SnowballPark(0);

            Piece ball = null;
            while (snowballSpare.Count > 0 && (ball == null || !ball.Alive))
            {
                ball = snowballSpare[snowballSpare.Count - 1];
                snowballSpare.RemoveAt(snowballSpare.Count - 1);
            }

            if (ball == null || !ball.Alive)
                ball = MakePiece(PrimitiveType.Sphere, WinterSnow, Vector3.one);

            float speed = handVelocity.magnitude;
            Vector3 heading = speed > 1f * scale ? handVelocity / speed : aim.normalized;
            if (speed > 1f * scale)
                heading = Vector3.Slerp(heading, aim.normalized, 0.25f).normalized;

            ball.Size = 0.085f * scale;
            ball.Velocity = heading * Mathf.Clamp(speed * 1.4f, 6f * scale, 18f * scale);
            ball.Born = now;
            ball.Object.transform.position = from + heading * (0.1f * scale);
            ball.Object.transform.localScale = Vector3.one * ball.Size;
            SetColor(ball, WinterSnow);
            ShowPiece(ball, true);
            snowballFlying.Add(ball);

            VRRig.LocalRig.PlayHandTapLocal(48, false, 0.15f);
            GorillaTagger.Instance.StartVibration(false, GorillaTagger.Instance.tapHapticStrength / 2f, 0.05f);
        }

        private static void SnowballPark(int index)
        {
            Piece ball = snowballFlying[index];
            snowballFlying.RemoveAt(index);
            if (ball == null || !ball.Alive)
                return;

            ShowPiece(ball, false);
            snowballSpare.Add(ball);
        }

        private static void SnowballSplat(Vector3 at, Vector3 normal, Vector3 velocity, float scale)
        {
            if (snowballPuffs == null)
                snowballPuffs = MakeWinterEmitter("Eclipse_SnowballPuffs", 400, 0.35f);

            Vector3 bounce = Vector3.Reflect(velocity.normalized, normal);
            ParticleSystem.EmitParams puff = new ParticleSystem.EmitParams { position = at + normal * (0.03f * scale) };
            for (int i = 0; i < 18; i++)
            {
                Vector3 heading = Vector3.Slerp(normal, Random.onUnitSphere, 0.55f) + bounce * 0.4f;
                puff.velocity = heading.normalized * (Random.Range(0.4f, 1.6f) * scale);
                puff.startSize = Random.Range(0.025f, 0.06f) * scale;
                puff.startLifetime = Random.Range(0.6f, 1.2f);
                puff.startColor = Color.Lerp(WinterSnow, WinterIce, Random.value * 0.4f);
                snowballPuffs.Emit(puff, 1);
            }

            VRRig.LocalRig.PlayHandTapLocal(84, false, 0.2f);
        }

        public static void DisableSnowballFight()
        {
            ClearPieces(snowballFlying);
            ClearPieces(snowballSpare);
            DestroyParticles(ref snowballPuffs);
            snowballHeld = true;
        }

        private static Mesh winterConeMesh, winterIcicleMesh;

        private static readonly Vector2[] WinterConeProfile = { new Vector2(0f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 1f) };

        private static readonly Vector2[] WinterIcicleProfile =
        {
            new Vector2(0f, 0f), new Vector2(0.08f, 0.2f), new Vector2(0.22f, 0.5f), new Vector2(0.4f, 0.82f), new Vector2(0.5f, 1f), new Vector2(0f, 1f)
        };

        private static Mesh WinterConeMesh
        {
            get
            {
                if (winterConeMesh != null)
                    return winterConeMesh;

                List<Vector3> vertices = new List<Vector3>();
                List<int> triangles = new List<int>();
                AddLathe(vertices, triangles, WinterConeProfile, 14);
                return winterConeMesh = FinishMesh("EclipseWinterCone", vertices, triangles);
            }
        }

        private static Mesh WinterIcicleMesh
        {
            get
            {
                if (winterIcicleMesh != null)
                    return winterIcicleMesh;

                List<Vector3> vertices = new List<Vector3>();
                List<int> triangles = new List<int>();
                AddLathe(vertices, triangles, WinterIcicleProfile, 10);
                return winterIcicleMesh = FinishMesh("EclipseWinterIcicle", vertices, triangles);
            }
        }

        private const int SnowmanMax = 5;
        private const float SnowmanGrowTime = 0.45f, SnowmanMeltTime = 1.6f;
        private static readonly List<Piece> snowmen = new List<Piece>();
        private static readonly List<Piece> snowmenMelting = new List<Piece>();
        private static ParticleSystem snowmanPuffs;
        private static bool snowmanHeld = true;
        private static int snowmanSessionBuilt;
        private static bool snowmanUnlocked;

        public static void EnableSnowmanBuilder() => snowmanHeld = true;

        public static void SnowmanBuilder()
        {
            float now = Time.time;
            float scale = Scale;

            if (Pressed(leftPrimary, ref snowmanHeld))
                SnowmanPlace(now, scale);

            for (int i = snowmen.Count - 1; i >= 0; i--)
            {
                Piece snowman = snowmen[i];
                if (!snowman.Alive)
                {
                    snowmen.RemoveAt(i);
                    continue;
                }

                float grow = Mathf.Clamp01((now - snowman.Born) / SnowmanGrowTime);
                if (grow < 1f)
                {
                    float pop = 1f + Mathf.Sin(grow * Mathf.PI) * 0.12f;
                    snowman.Object.transform.localScale = Vector3.one * (snowman.Size * Mathf.SmoothStep(0f, 1f, grow) * pop);
                }
                else if (snowman.Life <= 0f)
                {
                    snowman.Life = 1f;
                    snowman.Object.transform.localScale = Vector3.one * snowman.Size;
                }
            }

            for (int i = snowmenMelting.Count - 1; i >= 0; i--)
            {
                Piece snowman = snowmenMelting[i];
                if (!snowman.Alive)
                {
                    snowmenMelting.RemoveAt(i);
                    continue;
                }

                float melt = (now - snowman.Born) / SnowmanMeltTime;
                if (melt >= 1f)
                {
                    Discard(snowman);
                    snowmenMelting.RemoveAt(i);
                    continue;
                }

                float size = snowman.Size;
                snowman.Object.transform.localScale = new Vector3(size * (1f + melt * 0.35f), size * (1f - melt * 0.95f), size * (1f + melt * 0.35f));
                if (Random.value < 0.25f)
                    SnowmanPuff(snowman.Anchor + Random.insideUnitSphere * (0.3f * size) + Vector3.up * (0.2f * size * (1f - melt)), 2, size, 0.4f);
            }
        }

        private static void SnowmanPlace(float now, float scale)
        {
            Vector3 look = LookFlat();
            Vector3 from = Head.position + look * (1.1f * scale) + Vector3.up * (0.4f * scale);
            if (!Physics.Raycast(from, Vector3.down, out RaycastHit hit, 6f * scale, GTPlayer.Instance.locomotionEnabledLayers, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.45f)
            {
                GorillaTagger.Instance.StartVibration(true, GorillaTagger.Instance.tapHapticStrength / 3f, 0.04f);
                return;
            }

            if (snowmen.Count >= SnowmanMax)
            {
                Piece oldest = snowmen[0];
                snowmen.RemoveAt(0);
                if (oldest != null && oldest.Alive)
                {
                    oldest.Born = now;
                    oldest.Object.transform.localScale = Vector3.one * oldest.Size;
                    snowmenMelting.Add(oldest);
                    VRRig.LocalRig.PlayHandTapLocal(48, true, 0.2f);
                }
            }

            Piece made = SnowmanBuild(hit.point, Quaternion.LookRotation(-look, Vector3.up), scale);
            made.Born = now;
            made.Life = 0f;
            made.Anchor = hit.point;
            made.Object.transform.localScale = Vector3.zero;
            snowmen.Add(made);

            SnowmanPuff(hit.point + Vector3.up * (0.1f * scale), 22, scale, 1.2f);
            VRRig.LocalRig.PlayHandTapLocal(67, true, 0.3f);
            GorillaTagger.Instance.StartVibration(true, GorillaTagger.Instance.tapHapticStrength / 2f, 0.08f);

            snowmanSessionBuilt++;
            if (snowmanSessionBuilt >= SnowmanMax && !snowmanUnlocked)
            {
                snowmanUnlocked = true;
                Eclipse.Menu.Main.EclipseUnlock("Snow Day");
            }
        }

        private static Piece SnowmanBuild(Vector3 at, Quaternion facing, float scale)
        {
            GameObject root = new GameObject("Eclipse_Snowman");
            root.transform.SetPositionAndRotation(at, facing);
            Transform holder = root.transform;

            Renderer body = SnowmanPart(holder, PrimitiveType.Sphere, WinterSnow, new Vector3(0f, 0.28f, 0f), new Vector3(0.62f, 0.58f, 0.62f), Quaternion.identity);
            SnowmanPart(holder, PrimitiveType.Sphere, WinterSnow, new Vector3(0f, 0.72f, 0f), Vector3.one * 0.44f, Quaternion.identity);
            SnowmanPart(holder, PrimitiveType.Sphere, WinterSnow, new Vector3(0f, 1.06f, 0f), Vector3.one * 0.31f, Quaternion.identity);

            SnowmanPart(holder, PrimitiveType.Sphere, WinterCoal, new Vector3(-0.06f, 1.1f, 0.135f), Vector3.one * 0.04f, Quaternion.identity);
            SnowmanPart(holder, PrimitiveType.Sphere, WinterCoal, new Vector3(0.06f, 1.1f, 0.135f), Vector3.one * 0.04f, Quaternion.identity);
            for (int i = 0; i < 5; i++)
            {
                float x = (i - 2) * 0.028f;
                float y = 1.005f + (i - 2) * (i - 2) * 0.007f;
                SnowmanPart(holder, PrimitiveType.Sphere, WinterCoal, new Vector3(x, y, 0.14f), Vector3.one * 0.022f, Quaternion.identity);
            }

            for (int i = 0; i < 3; i++)
            {
                float y = 0.84f - i * 0.11f;
                float z = Mathf.Sqrt(Mathf.Max(0.0484f - (y - 0.72f) * (y - 0.72f), 0f)) - 0.005f;
                SnowmanPart(holder, PrimitiveType.Sphere, WinterCoal, new Vector3(0f, y, z), Vector3.one * 0.045f, Quaternion.identity);
            }

            Renderer nose = SnowmanPart(holder, PrimitiveType.Cube, new Color(1f, 0.5f, 0.1f, 1f), new Vector3(0f, 1.06f, 0.13f), new Vector3(0.05f, 0.17f, 0.05f), Quaternion.Euler(90f, 0f, 0f));
            nose.GetComponent<MeshFilter>().sharedMesh = WinterConeMesh;

            Color wood = new Color(0.36f, 0.22f, 0.11f, 1f);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 shoulder = new Vector3(side * 0.18f, 0.8f, 0f);
                Vector3 reach = new Vector3(side * 0.82f, 0.57f, 0f);
                SnowmanPart(holder, PrimitiveType.Cylinder, wood, shoulder + reach * 0.22f, new Vector3(0.024f, 0.22f, 0.024f), Quaternion.FromToRotation(Vector3.up, reach));

                Vector3 fork = shoulder + reach * 0.34f;
                Vector3 twig = new Vector3(side * 0.35f, 0.94f, 0.1f).normalized;
                SnowmanPart(holder, PrimitiveType.Cylinder, wood, fork + twig * 0.06f, new Vector3(0.016f, 0.06f, 0.016f), Quaternion.FromToRotation(Vector3.up, twig));
            }

            Color scarf = Accent;
            SnowmanPart(holder, PrimitiveType.Cylinder, scarf, new Vector3(0f, 0.9f, 0f), new Vector3(0.33f, 0.035f, 0.33f), Quaternion.identity);
            SnowmanPart(holder, PrimitiveType.Cube, scarf, new Vector3(0.09f, 0.8f, 0.19f), new Vector3(0.06f, 0.17f, 0.02f), Quaternion.Euler(-12f, 0f, 8f));

            Color hat = new Color(0.05f, 0.05f, 0.07f, 1f);
            SnowmanPart(holder, PrimitiveType.Cylinder, hat, new Vector3(0f, 1.19f, 0f), new Vector3(0.32f, 0.012f, 0.32f), Quaternion.identity);
            SnowmanPart(holder, PrimitiveType.Cylinder, hat, new Vector3(0f, 1.29f, 0f), new Vector3(0.2f, 0.09f, 0.2f), Quaternion.identity);
            SnowmanPart(holder, PrimitiveType.Cylinder, Second, new Vector3(0f, 1.225f, 0f), new Vector3(0.208f, 0.022f, 0.208f), Quaternion.identity);

            return new Piece { Object = root, Renderer = body, Size = scale, Seed = Random.value * 100f };
        }

        private static Renderer SnowmanPart(Transform holder, PrimitiveType type, Color color, Vector3 at, Vector3 size, Quaternion turn)
        {
            GameObject part = Extras.Primitive(type, color, size);
            part.transform.SetParent(holder, false);
            part.transform.localPosition = at;
            part.transform.localRotation = turn;
            return part.GetComponent<Renderer>();
        }

        private static void SnowmanPuff(Vector3 at, int count, float scale, float speed)
        {
            if (snowmanPuffs == null)
                snowmanPuffs = MakeWinterEmitter("Eclipse_SnowmanPuffs", 500, 0.2f, 1.6f);

            ParticleSystem.EmitParams puff = new ParticleSystem.EmitParams { position = at };
            for (int i = 0; i < count; i++)
            {
                Vector3 heading = Random.onUnitSphere;
                heading.y = Mathf.Abs(heading.y) * 0.8f + 0.2f;
                puff.velocity = heading * (Random.Range(0.3f, 1f) * speed * scale);
                puff.startSize = Random.Range(0.03f, 0.07f) * scale;
                puff.startLifetime = Random.Range(0.6f, 1.3f);
                puff.startColor = WinterSnow;
                snowmanPuffs.Emit(puff, 1);
            }
        }

        public static void DisableSnowmanBuilder()
        {
            ClearPieces(snowmen);
            ClearPieces(snowmenMelting);
            DestroyParticles(ref snowmanPuffs);
            snowmanHeld = true;
        }

        private static ParticleSystem frostBreath;
        private static float frostNextBreath, frostBreathUntil, frostFastCooldown;
        private static Vector3 frostLastLook;

        public static void FrostyBreath()
        {
            float now = Time.time;
            float dt = Time.deltaTime;
            float scale = Scale;
            Transform head = Head;

            if (frostBreath == null)
            {
                frostBreath = MakeWinterEmitter("Eclipse_FrostyBreath", 300, -0.03f, 3.2f);
                frostNextBreath = now + 0.6f;
                frostLastLook = head.forward;
            }

            float turn = Vector3.Angle(frostLastLook, head.forward) / Mathf.Max(dt, 0.001f);
            frostLastLook = head.forward;
            if (turn > 220f && now > frostFastCooldown)
            {
                frostFastCooldown = now + 0.7f;
                frostBreathUntil = Mathf.Max(frostBreathUntil, now + 0.3f);
            }

            if (now >= frostNextBreath)
            {
                frostNextBreath = now + Random.Range(2f, 3.2f);
                frostBreathUntil = now + 0.55f;
            }

            if (now > frostBreathUntil)
                return;

            Vector3 mouth = head.position + head.forward * (0.13f * scale) - head.up * (0.07f * scale);
            ParticleSystem.EmitParams puff = new ParticleSystem.EmitParams { position = mouth };
            int count = Random.value < 0.5f ? 1 : 2;
            for (int i = 0; i < count; i++)
            {
                Vector3 heading = head.forward + Random.insideUnitSphere * 0.25f - head.up * 0.15f;
                puff.velocity = heading * (Random.Range(0.35f, 0.6f) * scale);
                puff.startSize = Random.Range(0.035f, 0.06f) * scale;
                puff.startLifetime = Random.Range(0.9f, 1.4f);
                puff.startColor = new Color(0.92f, 0.95f, 1f, Random.Range(0.25f, 0.4f));
                frostBreath.Emit(puff, 1);
            }
        }

        public static void DisableFrostyBreath()
        {
            DestroyParticles(ref frostBreath);
            frostNextBreath = frostBreathUntil = frostFastCooldown = 0f;
        }

        private const int IcicleCount = 4;
        private static readonly Piece[] icicleLeft = new Piece[IcicleCount];
        private static readonly Piece[] icicleRight = new Piece[IcicleCount];
        private static Piece icicleGlowLeft, icicleGlowRight;
        private static ParticleSystem icicleDrips;
        private static Vector3 icicleLeanLeft, icicleLeanRight, icicleLastLeft, icicleLastRight;
        private static readonly Vector2[] IcicleSpots = { new Vector2(-0.03f, 0.015f), new Vector2(0.01f, -0.02f), new Vector2(0.035f, 0.02f), new Vector2(-0.005f, 0.04f) };
        private static readonly float[] IcicleLengths = { 0.12f, 0.09f, 0.075f, 0.055f };
        private static readonly float[] IcicleWidths = { 0.024f, 0.02f, 0.017f, 0.014f };

        public static void IcicleHands()
        {
            float dt = Time.deltaTime;
            float scale = Scale;
            if (icicleDrips == null)
            {
                icicleDrips = MakeWinterEmitter("Eclipse_IcicleDrips", 120, 0.5f);
                icicleLastLeft = LeftHand;
                icicleLastRight = RightHand;
            }

            IcicleHand(true, icicleLeft, ref icicleGlowLeft, ref icicleLeanLeft, ref icicleLastLeft, dt, scale);
            IcicleHand(false, icicleRight, ref icicleGlowRight, ref icicleLeanRight, ref icicleLastRight, dt, scale);
        }

        private static void IcicleHand(bool left, Piece[] icicles, ref Piece glow, ref Vector3 lean, ref Vector3 last, float dt, float scale)
        {
            Transform hand = left ? GorillaTagger.Instance.leftHandTransform : GorillaTagger.Instance.rightHandTransform;
            Vector3 position = hand.position;
            Vector3 velocity = (position - last) / Mathf.Max(dt, 0.001f);
            last = position;

            Vector3 wantLean = Vector3.ClampMagnitude(-velocity * (0.06f / Mathf.Max(scale, 0.01f)), 0.6f);
            wantLean.y = 0f;
            lean = Vector3.Lerp(lean, wantLean, Mathf.Clamp01(dt * 6f));
            Vector3 hang = (Vector3.up + lean).normalized;
            Quaternion turn = Quaternion.FromToRotation(Vector3.up, hang);

            Vector3 side = Vector3.ProjectOnPlane(hand.right, Vector3.up);
            Vector3 ahead = Vector3.ProjectOnPlane(hand.forward, Vector3.up);
            side = side.sqrMagnitude > 0.0001f ? side.normalized : Vector3.right;
            ahead = ahead.sqrMagnitude > 0.0001f ? ahead.normalized : Vector3.forward;
            Vector3 root = position + Vector3.down * (0.035f * scale);

            float now = Time.time;
            Color ice = new Color(WinterIce.r, WinterIce.g, WinterIce.b, 0.82f);
            for (int i = 0; i < IcicleCount; i++)
            {
                Piece icicle = icicles[i];
                if (icicle == null || !icicle.Alive)
                    icicle = icicles[i] = MakeShaped(WinterIcicleMesh, ice);

                Vector3 anchor = root + (side * IcicleSpots[i].x + ahead * IcicleSpots[i].y) * scale;
                float length = IcicleLengths[i] * scale;
                Transform body = icicle.Object.transform;
                body.SetPositionAndRotation(anchor - hang * length, turn);
                body.localScale = new Vector3(IcicleWidths[i] * scale, length, IcicleWidths[i] * scale);

                if (Random.value < dt * 0.35f)
                {
                    ParticleSystem.EmitParams drip = new ParticleSystem.EmitParams
                    {
                        position = anchor - hang * length,
                        velocity = Vector3.down * (0.2f * scale),
                        startSize = Random.Range(0.012f, 0.022f) * scale,
                        startLifetime = Random.Range(0.8f, 1.3f),
                        startColor = Color.Lerp(Color.white, WinterIce, Random.value)
                    };
                    icicleDrips.Emit(drip, 1);
                }
            }

            Ensure(ref glow, PrimitiveType.Sphere, WinterIce);
            float pulse = 1f + Mathf.Sin(now * 2.2f + (left ? 0f : 1.7f)) * 0.08f;
            glow.Object.transform.position = position;
            glow.Object.transform.localScale = Vector3.one * (0.14f * scale * pulse);
            SetAlpha(glow, Color.Lerp(WinterIce, Accent, 0.15f), 0.1f + Mathf.Sin(now * 1.3f + (left ? 0.5f : 0f)) * 0.03f);
        }

        public static void DisableIcicleHands()
        {
            for (int i = 0; i < IcicleCount; i++)
            {
                DiscardPiece(ref icicleLeft[i]);
                DiscardPiece(ref icicleRight[i]);
            }

            DiscardPiece(ref icicleGlowLeft);
            DiscardPiece(ref icicleGlowRight);
            DestroyParticles(ref icicleDrips);
            icicleLeanLeft = icicleLeanRight = Vector3.zero;
        }

        private const int FrostTrailMax = 64, FrostTrailLines = 4;
        private const float FrostTrailLife = 4.5f, FrostTrailStep = 0.22f;
        private static readonly Vector3[] frostTrailPoints = new Vector3[FrostTrailMax];
        private static readonly float[] frostTrailTimes = new float[FrostTrailMax];
        private static readonly bool[] frostTrailBreaks = new bool[FrostTrailMax];
        private static readonly LineRenderer[] frostTrailLines = new LineRenderer[FrostTrailLines];
        private static readonly Vector3[] frostTrailBuffer = new Vector3[FrostTrailMax];
        private static ParticleSystem frostTrailSparkles;
        private static int frostTrailStart, frostTrailCount;
        private static bool frostTrailGap = true;

        public static void FrostTrail()
        {
            float now = Time.time;
            float scale = Scale;

            if (frostTrailSparkles == null)
                frostTrailSparkles = MakeWinterEmitter("Eclipse_FrostTrailSparkles", 200, -0.02f);

            for (int i = 0; i < FrostTrailLines; i++)
                if (frostTrailLines[i] == null)
                {
                    frostTrailLines[i] = MakeLine("Eclipse_FrostTrail", 0.05f);
                    frostTrailLines[i].numCapVertices = 2;
                    frostTrailLines[i].alignment = LineAlignment.TransformZ;
                    frostTrailLines[i].transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                }

            while (frostTrailCount > 0 && now - frostTrailTimes[frostTrailStart] > FrostTrailLife)
            {
                frostTrailStart = (frostTrailStart + 1) % FrostTrailMax;
                frostTrailCount--;
                if (frostTrailCount > 0)
                    frostTrailBreaks[frostTrailStart] = true;
            }

            Vector3 body = BodyPosition;
            if (Physics.Raycast(body, Vector3.down, out RaycastHit hit, 1.25f * scale, GTPlayer.Instance.locomotionEnabledLayers, QueryTriggerInteraction.Ignore) && hit.normal.y > 0.5f)
            {
                Vector3 spot = hit.point + hit.normal * (0.012f * scale);
                int newest = (frostTrailStart + frostTrailCount - 1 + FrostTrailMax) % FrostTrailMax;
                bool far = frostTrailCount == 0 || (spot - frostTrailPoints[newest]).sqrMagnitude > FrostTrailStep * FrostTrailStep * scale * scale;
                if (far)
                {
                    bool gap = frostTrailGap || frostTrailCount == 0 || (spot - frostTrailPoints[newest]).sqrMagnitude > 1.2f * 1.2f * scale * scale;
                    if (frostTrailCount == FrostTrailMax)
                    {
                        frostTrailStart = (frostTrailStart + 1) % FrostTrailMax;
                        frostTrailCount--;
                        frostTrailBreaks[frostTrailStart] = true;
                    }

                    int slot = (frostTrailStart + frostTrailCount) % FrostTrailMax;
                    frostTrailPoints[slot] = spot;
                    frostTrailTimes[slot] = now;
                    frostTrailBreaks[slot] = gap;
                    frostTrailCount++;
                    frostTrailGap = false;

                    ParticleSystem.EmitParams sparkle = new ParticleSystem.EmitParams();
                    for (int i = 0; i < 3; i++)
                    {
                        sparkle.position = spot + new Vector3(Random.Range(-0.08f, 0.08f), 0.01f, Random.Range(-0.08f, 0.08f)) * scale;
                        sparkle.velocity = Vector3.up * (Random.Range(0.02f, 0.12f) * scale);
                        sparkle.startSize = Random.Range(0.012f, 0.03f) * scale;
                        sparkle.startLifetime = Random.Range(0.6f, 1.6f);
                        sparkle.startColor = Color.Lerp(Color.white, Color.Lerp(WinterIce, Second, 0.25f), Random.value);
                        frostTrailSparkles.Emit(sparkle, 1);
                    }
                }
            }
            else
                frostTrailGap = true;

            if (frostTrailCount > 1 && Random.value < 0.35f)
            {
                int pick = (frostTrailStart + Random.Range(0, frostTrailCount)) % FrostTrailMax;
                ParticleSystem.EmitParams twinkle = new ParticleSystem.EmitParams
                {
                    position = frostTrailPoints[pick] + new Vector3(Random.Range(-0.06f, 0.06f), 0.015f, Random.Range(-0.06f, 0.06f)) * scale,
                    velocity = Vector3.zero,
                    startSize = Random.Range(0.015f, 0.035f) * scale,
                    startLifetime = Random.Range(0.3f, 0.7f),
                    startColor = Color.white
                };
                frostTrailSparkles.Emit(twinkle, 1);
            }

            FrostTrailDraw(now, scale);
        }

        private static void FrostTrailDraw(float now, float scale)
        {
            int line = 0;
            int filled = 0;
            float oldest = now;
            for (int n = 0; n <= frostTrailCount; n++)
            {
                int slot = (frostTrailStart + n) % FrostTrailMax;
                bool end = n == frostTrailCount || (n > 0 && frostTrailBreaks[slot]);
                if (end && filled > 0)
                {
                    if (line < FrostTrailLines)
                        FrostTrailShow(frostTrailLines[line], filled, oldest, now, scale);
                    line++;
                    filled = 0;
                }

                if (n == frostTrailCount)
                    break;

                if (filled == 0)
                    oldest = frostTrailTimes[slot];
                frostTrailBuffer[filled++] = frostTrailPoints[slot];
            }

            for (int i = line; i < FrostTrailLines; i++)
                if (frostTrailLines[i] != null && frostTrailLines[i].enabled)
                    frostTrailLines[i].enabled = false;
        }

        private static void FrostTrailShow(LineRenderer line, int count, float oldest, float now, float scale)
        {
            if (count < 2)
            {
                line.enabled = false;
                return;
            }

            line.enabled = true;
            if (line.positionCount != count)
                line.positionCount = count;
            for (int i = 0; i < count; i++)
                line.SetPosition(i, frostTrailBuffer[i]);
            line.startWidth = 0.035f * scale;
            line.endWidth = 0.06f * scale;

            float shimmer = 0.85f + Mathf.Sin(now * 5f) * 0.1f;
            float tail = Mathf.Clamp01((FrostTrailLife - (now - oldest)) / 2f);
            Color frost = Color.Lerp(WinterIce, Second, 0.2f);
            line.startColor = WithAlpha(frost, tail * 0.6f);
            line.endColor = WithAlpha(Color.Lerp(Color.white, frost, 0.4f), shimmer);
        }

        public static void DisableFrostTrail()
        {
            for (int i = 0; i < FrostTrailLines; i++)
                DestroyLine(ref frostTrailLines[i]);
            DestroyParticles(ref frostTrailSparkles);
            frostTrailStart = frostTrailCount = 0;
            frostTrailGap = true;
        }

        private const float BlizzardRise = 2.5f, BlizzardFall = 3.5f;
        private static ParticleSystem blizzardSnow, blizzardStreaks;
        private static float blizzardStrength, blizzardNextRumble;

        public static void Blizzard()
        {
            float now = Time.time;
            float dt = Time.deltaTime;
            float scale = Scale;

            blizzardStrength = rightSecondary
                ? Mathf.MoveTowards(blizzardStrength, 1f, dt / BlizzardRise)
                : Mathf.MoveTowards(blizzardStrength, 0f, dt / BlizzardFall);

            if (blizzardSnow == null)
                blizzardSnow = BlizzardMake("Eclipse_BlizzardSnow", 1400, false);
            if (blizzardStreaks == null)
                blizzardStreaks = BlizzardMake("Eclipse_BlizzardStreaks", 500, true);

            float strength = blizzardStrength;
            float eased = strength * strength * (3f - 2f * strength);
            Vector3 centre = Head.position + Vector3.up * (0.5f * scale);
            Follow(blizzardSnow, centre);
            Follow(blizzardStreaks, centre);

            var snowEmission = blizzardSnow.emission;
            snowEmission.rateOverTime = eased * 420f;
            var streakEmission = blizzardStreaks.emission;
            streakEmission.rateOverTime = eased * eased * 140f;

            float swirl = 0.8f + eased * 2.2f;
            var snowSpin = blizzardSnow.velocityOverLifetime;
            snowSpin.orbitalY = new ParticleSystem.MinMaxCurve(swirl);
            var streakSpin = blizzardStreaks.velocityOverLifetime;
            streakSpin.orbitalY = new ParticleSystem.MinMaxCurve(swirl * 1.3f);

            var snowNoise = blizzardSnow.noise;
            snowNoise.strength = new ParticleSystem.MinMaxCurve(0.4f + eased * 1.4f);

            if (eased > 0.6f && now >= blizzardNextRumble)
            {
                blizzardNextRumble = now + Random.Range(0.35f, 0.7f);
                float buzz = GorillaTagger.Instance.tapHapticStrength * 0.15f * eased;
                GorillaTagger.Instance.StartVibration(true, buzz, 0.05f);
                GorillaTagger.Instance.StartVibration(false, buzz, 0.05f);
            }
        }

        private static ParticleSystem BlizzardMake(string name, int maxParticles, bool streaks)
        {
            return MakeParticles(name, null, particles =>
            {
                var main = particles.main;
                main.loop = true;
                main.startLifetime = streaks ? new ParticleSystem.MinMaxCurve(0.8f, 1.4f) : new ParticleSystem.MinMaxCurve(1.8f, 3.2f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.8f);
                main.startSize = streaks ? new ParticleSystem.MinMaxCurve(0.01f, 0.02f) : new ParticleSystem.MinMaxCurve(0.02f, 0.06f);
                main.startColor = new ParticleSystem.MinMaxGradient(WinterSnow, new Color(0.8f, 0.88f, 1f, 0.85f));
                main.gravityModifier = streaks ? 0.02f : 0.06f;
                main.maxParticles = maxParticles;

                var emission = particles.emission;
                emission.rateOverTime = 0f;

                var shape = particles.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = streaks ? 4f : 5.5f;
                shape.radiusThickness = 0.75f;

                var velocity = particles.velocityOverLifetime;
                velocity.enabled = true;
                velocity.space = ParticleSystemSimulationSpace.Local;
                velocity.x = new ParticleSystem.MinMaxCurve(0f);
                velocity.y = new ParticleSystem.MinMaxCurve(streaks ? -0.3f : -0.6f);
                velocity.z = new ParticleSystem.MinMaxCurve(0f);
                velocity.orbitalY = new ParticleSystem.MinMaxCurve(0.8f);
                velocity.radial = new ParticleSystem.MinMaxCurve(-0.25f);

                var noise = particles.noise;
                noise.enabled = true;
                noise.strength = new ParticleSystem.MinMaxCurve(0.4f);
                noise.frequency = 0.45f;
                noise.scrollSpeed = 0.6f;
                noise.quality = ParticleSystemNoiseQuality.Low;

                var fade = particles.colorOverLifetime;
                fade.enabled = true;
                fade.color = new ParticleSystem.MinMaxGradient(FadeInOut());

                if (streaks)
                {
                    ParticleSystemRenderer renderer = particles.GetComponent<ParticleSystemRenderer>();
                    renderer.renderMode = ParticleSystemRenderMode.Stretch;
                    renderer.velocityScale = 0.08f;
                    renderer.lengthScale = 3f;
                }
            });
        }

        public static void DisableBlizzard()
        {
            DestroyParticles(ref blizzardSnow);
            DestroyParticles(ref blizzardStreaks);
            blizzardStrength = 0f;
            blizzardNextRumble = 0f;
        }

        private const int WinterAuroraColumns = 80, WinterAuroraRows = 4, WinterAuroraLayers = 2;
        private const float WinterAuroraArc = 230f;
        private static readonly float[] WinterAuroraRowHeights = { 0f, 0.1f, 0.45f, 1f };
        private static readonly float[] WinterAuroraRowAlphas = { 0.12f, 0.62f, 0.32f, 0f };
        private static readonly float[] WinterAuroraRadius = { 150f, 185f };
        private static readonly float[] WinterAuroraBase = { 62f, 92f };
        private static readonly float[] WinterAuroraTall = { 55f, 70f };
        private static readonly float[] WinterAuroraPhase = { 0f, 2.4f };
        private static readonly Color[] WinterAuroraLow = { new Color(0.2f, 1f, 0.55f), new Color(0.62f, 0.32f, 1f) };
        private static readonly Color[] WinterAuroraHigh = { new Color(0.25f, 0.9f, 0.85f), new Color(0.95f, 0.45f, 0.95f) };
        private static readonly GameObject[] winterAuroraCurtains = new GameObject[WinterAuroraLayers];
        private static readonly Mesh[] winterAuroraMeshes = new Mesh[WinterAuroraLayers];
        private static readonly Vector3[][] winterAuroraVertices = new Vector3[WinterAuroraLayers][];
        private static readonly Color32[][] winterAuroraColors = new Color32[WinterAuroraLayers][];

        public static void WinterAurora()
        {
            SkyKeepFarClip();

            float now = Time.time;
            Vector3 centre = Head.position;
            for (int layer = 0; layer < WinterAuroraLayers; layer++)
            {
                GameObject curtain = winterAuroraCurtains[layer];
                if (curtain == null)
                {
                    curtain = winterAuroraCurtains[layer] = new GameObject("Eclipse_WinterAurora");
                    curtain.AddComponent<MeshFilter>().sharedMesh = WinterAuroraMesh(layer);
                    MeshRenderer renderer = curtain.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = VertexColored;
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                }

                curtain.transform.SetPositionAndRotation(centre, Quaternion.identity);
                WinterAuroraRipple(layer, now);
            }
        }

        private static Mesh WinterAuroraMesh(int layer)
        {
            if (winterAuroraMeshes[layer] != null)
                return winterAuroraMeshes[layer];

            int count = WinterAuroraColumns * WinterAuroraRows;
            winterAuroraVertices[layer] = new Vector3[count];
            winterAuroraColors[layer] = new Color32[count];

            int[] triangles = new int[(WinterAuroraColumns - 1) * (WinterAuroraRows - 1) * 6];
            int next = 0;
            for (int column = 0; column < WinterAuroraColumns - 1; column++)
                for (int row = 0; row < WinterAuroraRows - 1; row++)
                {
                    int a = column * WinterAuroraRows + row, b = a + 1, c = a + WinterAuroraRows, d = c + 1;
                    triangles[next++] = a;
                    triangles[next++] = b;
                    triangles[next++] = c;
                    triangles[next++] = b;
                    triangles[next++] = d;
                    triangles[next++] = c;
                }

            Mesh mesh = new Mesh { name = layer == 0 ? "EclipseWinterAuroraGreen" : "EclipseWinterAuroraViolet" };
            mesh.MarkDynamic();
            mesh.vertices = winterAuroraVertices[layer];
            mesh.colors32 = winterAuroraColors[layer];
            mesh.triangles = triangles;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 500f);
            mesh.hideFlags = HideFlags.DontUnloadUnusedAsset;
            winterAuroraMeshes[layer] = mesh;
            return mesh;
        }

        private static void WinterAuroraRipple(int layer, float now)
        {
            Mesh mesh = winterAuroraMeshes[layer];
            Vector3[] vertices = winterAuroraVertices[layer];
            Color32[] colors = winterAuroraColors[layer];
            if (mesh == null || vertices == null || colors == null)
                return;

            float phase = WinterAuroraPhase[layer];
            float radius = WinterAuroraRadius[layer];
            float floor = WinterAuroraBase[layer];
            float tall = WinterAuroraTall[layer];
            Color low = WinterAuroraLow[layer];
            Color high = WinterAuroraHigh[layer];
            float arc = WinterAuroraArc * Mathf.Deg2Rad;
            float slow = now * (layer == 0 ? 1f : 0.8f);

            for (int column = 0; column < WinterAuroraColumns; column++)
            {
                float along = column / (float)(WinterAuroraColumns - 1);
                float angle = (along - 0.5f) * arc + Mathf.PI * 0.5f;
                float fold = Mathf.Sin(angle * 6f + slow * 0.22f + phase) * 9f + Mathf.Sin(angle * 13f - slow * 0.37f + phase) * 3.5f;
                float height = tall * (0.75f + 0.25f * Mathf.Sin(angle * 4f + slow * 0.15f + phase * 1.3f));
                float bright = 0.55f + 0.45f * Mathf.Sin(angle * 9f - slow * 0.6f + phase) * Mathf.Sin(angle * 3f + slow * 0.2f);
                float edge = Mathf.Clamp01(along * 8f) * Mathf.Clamp01((1f - along) * 8f);

                for (int row = 0; row < WinterAuroraRows; row++)
                {
                    float rise = WinterAuroraRowHeights[row];
                    float sway = Mathf.Sin(slow * 0.3f + angle * 3f + phase) * 0.035f * rise;
                    float bend = angle + sway;
                    float reach = radius + fold * (1f + rise * 0.6f);
                    vertices[column * WinterAuroraRows + row] = new Vector3(Mathf.Cos(bend) * reach, floor + rise * height, Mathf.Sin(bend) * reach);

                    Color tint = Color.Lerp(low, high, rise);
                    float alpha = WinterAuroraRowAlphas[row] * Mathf.Clamp01(bright) * edge;
                    colors[column * WinterAuroraRows + row] = new Color32((byte)(tint.r * 255f), (byte)(tint.g * 255f), (byte)(tint.b * 255f), (byte)(Mathf.Clamp01(alpha) * 255f));
                }
            }

            mesh.vertices = vertices;
            mesh.colors32 = colors;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 500f);
        }

        public static void DisableWinterAurora()
        {
            for (int layer = 0; layer < WinterAuroraLayers; layer++)
                if (winterAuroraCurtains[layer] != null)
                {
                    Object.Destroy(winterAuroraCurtains[layer]);
                    winterAuroraCurtains[layer] = null;
                }

            SkyReleaseFarClip();
        }
    }
}
