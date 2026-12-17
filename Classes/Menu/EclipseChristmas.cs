/*
 * Eclipse Menu  Classes/Menu/EclipseChristmas.cs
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

using Eclipse.Menu;
using Eclipse.Mods;
using System;
using UnityEngine;

namespace Eclipse.Classes.Menu
{
    public static class EclipseChristmas
    {
        private const string UnlitShaderName = "Universal Render Pipeline/Unlit";

        private static Material snowMaterial;
        private static Material bulbMaterial;
        private static Material wireMaterial;

        public static readonly Color[] BulbColors =
        {
            new Color(1f, 0.22f, 0.22f),
            new Color(0.3f, 1f, 0.42f),
            new Color(1f, 0.8f, 0.28f),
            new Color(0.36f, 0.62f, 1f)
        };

        public static bool InSeason
        {
            get
            {
                DateTime today = DateTime.Now;
                return today.Month == 12 || (today.Month == 1 && today.Day <= 6);
            }
        }

        public static bool Showing => InSeason && !Main.disableChristmasDecorations;

        public static void Apply(GameObject menu, GameObject background)
        {
            if (!Showing || menu == null || background == null)
                return;

            Vector3 menuScale = menu.transform.localScale;
            if (menuScale.x <= 0f || menuScale.y <= 0f || menuScale.z <= 0f)
                return;

            Material snow = Unlit(ref snowMaterial, new Color(0.95f, 0.97f, 1f));
            Material bulbs = Unlit(ref bulbMaterial, Color.white);
            Material wire = Unlit(ref wireMaterial, new Color(0.06f, 0.24f, 0.1f));
            if (snow == null || bulbs == null || wire == null)
                return;

            Vector3 centre = background.transform.localPosition;
            Vector3 size = background.transform.localScale;
            float half = size.y * 0.5f;
            float top = centre.z + size.z * 0.5f;
            float front = centre.x + size.x * 0.5f;

            GameObject root = new GameObject("EclipseChristmas");
            root.transform.SetParent(menu.transform, false);
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            int lumps = Mathf.Max(5, Mathf.RoundToInt(half * 12f));
            for (int i = 0; i < lumps; i++)
            {
                float t = (i + 0.5f) / lumps;
                float wobble = Mathf.Sin(i * 2.3f + 0.7f) * 0.5f + 0.5f;
                Vector3 lumpSize = new Vector3(0.03f, 0.06f + wobble * 0.025f, 0.018f + wobble * 0.012f);
                Vector3 local = Local(lumpSize, menuScale);
                Piece(root, PrimitiveType.Sphere, snow, new Vector3(centre.x, Mathf.Lerp(-half, half, t), top + local.z * 0.3f), local);
            }

            float wireZ = top - 0.026f / menuScale.z;
            float wireX = front + 0.006f / menuScale.x;
            Piece(root, PrimitiveType.Cube, wire, new Vector3(wireX, 0f, wireZ), new Vector3(0.004f / menuScale.x, half * 2f, 0.004f / menuScale.z));

            int count = Mathf.Max(8, Mathf.RoundToInt(half * 26f));
            Renderer[] lights = new Renderer[count];
            Vector3 bulbSize = Local(new Vector3(0.012f, 0.012f, 0.017f), menuScale);
            for (int i = 0; i < count; i++)
            {
                float t = (i + 0.5f) / count;
                float sag = Mathf.Abs(Mathf.Sin(t * Mathf.PI * Mathf.Max(2, count / 4))) * 0.012f;
                Vector3 position = new Vector3(wireX + 0.004f / menuScale.x, Mathf.Lerp(-half, half, t), wireZ - (0.01f + sag) / menuScale.z);
                lights[i] = Piece(root, PrimitiveType.Sphere, bulbs, position, bulbSize).GetComponent<Renderer>();
            }

            root.AddComponent<EclipseChristmasLights>().Init(lights);

            GameObject flakes = new GameObject("EclipseChristmasSnow");
            flakes.transform.SetParent(root.transform, false);
            flakes.transform.localPosition = new Vector3(front, 0f, top + 0.02f / menuScale.z);
            flakes.transform.localRotation = Quaternion.identity;
            flakes.transform.localScale = new Vector3(1f / menuScale.x, 1f / menuScale.y, 1f / menuScale.z);

            ParticleSystem system = flakes.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            flakes.GetComponent<ParticleSystemRenderer>().material = Custom.VertexColored;

            var main = system.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.005f, 0.011f);
            main.startColor = new Color(1f, 1f, 1f, 0.9f);
            main.gravityModifier = 0.012f;
            main.maxParticles = 60;

            var emission = system.emission;
            emission.rateOverTime = 14f;

            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.02f, half * 2f * menuScale.y, 0.01f);

            var fade = system.colorOverLifetime;
            fade.enabled = true;
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.15f), new GradientAlphaKey(0.9f, 0.7f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;

            var drift = system.noise;
            drift.enabled = true;
            drift.strength = 0.04f;
            drift.frequency = 0.6f;

            system.Play();
        }

        private static Vector3 Local(Vector3 world, Vector3 menuScale) =>
            new Vector3(world.x / menuScale.x, world.y / menuScale.y, world.z / menuScale.z);

        private static GameObject Piece(GameObject parent, PrimitiveType type, Material material, Vector3 position, Vector3 scale)
        {
            GameObject piece = GameObject.CreatePrimitive(type);
            UnityEngine.Object.Destroy(piece.GetComponent<Collider>());
            piece.transform.SetParent(parent.transform, false);
            piece.transform.localRotation = Quaternion.identity;
            piece.transform.localPosition = position;
            piece.transform.localScale = scale;
            piece.GetComponent<Renderer>().sharedMaterial = material;
            return piece;
        }

        private static Material Unlit(ref Material material, Color color)
        {
            if (material != null)
                return material;

            Shader shader = Shader.Find(UnlitShaderName);
            if (shader == null)
                return null;

            material = new Material(shader) { color = color, hideFlags = HideFlags.DontUnloadUnusedAsset };
            return material;
        }
    }

    public class EclipseChristmasLights : MonoBehaviour
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorProperty = Shader.PropertyToID("_Color");

        private Renderer[] bulbs;
        private MaterialPropertyBlock block;

        public void Init(Renderer[] lights)
        {
            bulbs = lights;
            block = new MaterialPropertyBlock();
            Update();
        }

        public void Update()
        {
            if (bulbs == null)
                return;

            float time = Time.time;
            for (int i = 0; i < bulbs.Length; i++)
            {
                Renderer bulb = bulbs[i];
                if (bulb == null)
                    continue;

                float chase = Mathf.Sin(time * 3.2f - i * 0.85f);
                float twinkle = Mathf.Sin(time * 7.3f + i * 2.1f) * 0.08f;
                float brightness = Mathf.Clamp01(0.45f + Mathf.Max(0f, chase) * 0.55f + twinkle);
                Color color = EclipseChristmas.BulbColors[i % EclipseChristmas.BulbColors.Length] * brightness;
                color.a = 1f;

                block.SetColor(BaseColor, color);
                block.SetColor(ColorProperty, color);
                bulb.SetPropertyBlock(block);
            }
        }
    }
}
