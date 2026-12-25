using System.Collections.Generic;
using UnityEngine;

namespace Tidewalk.Runtime
{
    /// <summary>
    /// Procedural low-poly Monument-Valley-inspired mesh generator.
    /// Produces crisp faceted silhouettes with subtle bevels, vertex-color ambient gradients,
    /// and clean pivots (top surface = 0 for tiles/rafts, feet = 0 for player).
    /// Zero external downloads needed; meshes can be swapped with Kenney/Quaternius kits anytime.
    /// </summary>
    public static class TempleMeshBuilder
    {
        private sealed class Builder
        {
            public readonly List<Vector3> Verts = new List<Vector3>(256);
            public readonly List<Vector3> Norms = new List<Vector3>(256);
            public readonly List<Vector2> Uvs = new List<Vector2>(256);
            public readonly List<Color> Colors = new List<Color>(256);
            public readonly List<int> Tris = new List<int>(384);

            public void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col)
            {
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                int idx = Verts.Count;
                Verts.Add(a); Verts.Add(b); Verts.Add(c); Verts.Add(d);
                Norms.Add(n); Norms.Add(n); Norms.Add(n); Norms.Add(n);
                Uvs.Add(new Vector2(0, 0)); Uvs.Add(new Vector2(0, 1));
                Uvs.Add(new Vector2(1, 1)); Uvs.Add(new Vector2(1, 0));
                Colors.Add(col); Colors.Add(col); Colors.Add(col); Colors.Add(col);
                Tris.Add(idx); Tris.Add(idx + 1); Tris.Add(idx + 2);
                Tris.Add(idx); Tris.Add(idx + 2); Tris.Add(idx + 3);
            }

            public void AddBox(Vector3 center, Vector3 size, Color topCol, Color sideCol, Color botCol)
            {
                Vector3 h = size * 0.5f;
                Vector3 p000 = center + new Vector3(-h.x, -h.y, -h.z);
                Vector3 p001 = center + new Vector3(-h.x, -h.y, h.z);
                Vector3 p010 = center + new Vector3(-h.x, h.y, -h.z);
                Vector3 p011 = center + new Vector3(-h.x, h.y, h.z);
                Vector3 p100 = center + new Vector3(h.x, -h.y, -h.z);
                Vector3 p101 = center + new Vector3(h.x, -h.y, h.z);
                Vector3 p110 = center + new Vector3(h.x, h.y, -h.z);
                Vector3 p111 = center + new Vector3(h.x, h.y, h.z);

                // +Y top
                AddQuad(p010, p011, p111, p110, topCol);
                // -Y bottom
                AddQuad(p001, p000, p100, p101, botCol);
                // -Z front
                AddQuad(p000, p010, p110, p100, sideCol);
                // +Z back
                AddQuad(p101, p111, p011, p001, sideCol * 0.96f);
                // -X left
                AddQuad(p001, p011, p010, p000, sideCol * 0.93f);
                // +X right
                AddQuad(p100, p110, p111, p101, sideCol * 1.02f);
            }

            public void AddBeveledBox(float width, float height, float depth, float lipHeight, float lipInset, Color topCol, Color sideCol, Color lipCol)
            {
                float hw = width * 0.5f;
                float hd = depth * 0.5f;
                float bodyH = Mathf.Max(0.05f, height - lipHeight);

                // Main lower shaft (extends from -height down to -lipHeight)
                AddBox(
                    new Vector3(0f, -lipHeight - bodyH * 0.5f, 0f),
                    new Vector3(width - lipInset * 2f, bodyH, depth - lipInset * 2f),
                    sideCol, sideCol, sideCol * 0.85f);

                // Crisp projecting top cornice / lip (extends from -lipHeight to 0)
                AddBox(
                    new Vector3(0f, -lipHeight * 0.5f, 0f),
                    new Vector3(width, lipHeight, depth),
                    topCol, lipCol, lipCol * 0.90f);

                // Slight inner stepped bevel frame on top? Keep clean single cap for crisp isometric grid readability.
                _ = hw; _ = hd;
            }

            public void AddCylinder(Vector3 center, float radiusBottom, float radiusTop, float height, int sides, Color topCol, Color sideCol)
            {
                float hy = height * 0.5f;
                Vector3 topCenter = center + new Vector3(0f, hy, 0f);
                Vector3 botCenter = center + new Vector3(0f, -hy, 0f);

                for (int i = 0; i < sides; i++)
                {
                    float a0 = (i / (float)sides) * Mathf.PI * 2f;
                    float a1 = ((i + 1) / (float)sides) * Mathf.PI * 2f;
                    Vector3 b0 = botCenter + new Vector3(Mathf.Cos(a0) * radiusBottom, 0f, Mathf.Sin(a0) * radiusBottom);
                    Vector3 b1 = botCenter + new Vector3(Mathf.Cos(a1) * radiusBottom, 0f, Mathf.Sin(a1) * radiusBottom);
                    Vector3 t0 = topCenter + new Vector3(Mathf.Cos(a0) * radiusTop, 0f, Mathf.Sin(a0) * radiusTop);
                    Vector3 t1 = topCenter + new Vector3(Mathf.Cos(a1) * radiusTop, 0f, Mathf.Sin(a1) * radiusTop);

                    AddQuad(b0, t0, t1, b1, sideCol);

                    // Top cap triangle
                    int idx = Verts.Count;
                    Verts.Add(topCenter); Verts.Add(t1); Verts.Add(t0);
                    Norms.Add(Vector3.up); Norms.Add(Vector3.up); Norms.Add(Vector3.up);
                    Uvs.Add(Vector2.zero); Uvs.Add(Vector2.up); Uvs.Add(Vector2.right);
                    Colors.Add(topCol); Colors.Add(topCol); Colors.Add(topCol);
                    Tris.Add(idx); Tris.Add(idx + 1); Tris.Add(idx + 2);
                }
            }

            public Mesh ToMesh(string meshName)
            {
                var mesh = new Mesh { name = meshName };
                mesh.SetVertices(Verts);
                mesh.SetNormals(Norms);
                mesh.SetUVs(0, Uvs);
                mesh.SetColors(Colors);
                mesh.SetTriangles(Tris, 0);
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        /// <summary>
        /// Beveled stone block with top surface at local y = 0 and total height = 4.2 units downward
        /// (so placing it at surface Y always keeps its solid base deeply grounded beneath water).
        /// </summary>
        public static Mesh BuildStoneTileMesh()
        {
            var b = new Builder();
            b.AddBeveledBox(
                width: 0.96f,
                height: 4.5f,
                depth: 0.96f,
                lipHeight: 0.14f,
                lipInset: 0.035f,
                topCol: Color.white,
                sideCol: new Color(0.95f, 0.95f, 0.97f),
                lipCol: new Color(0.98f, 0.97f, 0.99f));
            return b.ToMesh("Tidewalk_StoneTile");
        }

        /// <summary>
        /// Tiered Monument-Valley-style pillar extending downward from local y = 0.
        /// </summary>
        public static Mesh BuildPillarMesh()
        {
            var b = new Builder();
            // Tapered base shaft reaching deeply underwater
            b.AddBox(new Vector3(0f, -2.5f, 0f), new Vector3(0.56f, 4.4f, 0.56f),
                Color.white, new Color(0.92f, 0.92f, 0.95f), new Color(0.8f, 0.8f, 0.88f));
            // Mid fluted collar
            b.AddBox(new Vector3(0f, -0.22f, 0f), new Vector3(0.68f, 0.16f, 0.68f),
                Color.white, new Color(0.97f, 0.95f, 0.98f), new Color(0.88f, 0.86f, 0.92f));
            // Stepped capital top
            b.AddBox(new Vector3(0f, -0.07f, 0f), new Vector3(0.76f, 0.14f, 0.76f),
                Color.white, Color.white, new Color(0.90f, 0.88f, 0.94f));
            // Delicate finial diamond prism
            b.AddCylinder(new Vector3(0f, 0.16f, 0f), 0.16f, 0.01f, 0.32f, 6,
                Color.white, new Color(0.96f, 0.94f, 0.99f));
            return b.ToMesh("Tidewalk_Pillar");
        }

        /// <summary>
        /// Raft timber deck mesh (top surface at local y = 0) with plank grooves & 4 corner posts.
        /// </summary>
        public static Mesh BuildRaftDeckMesh()
        {
            var b = new Builder();
            // Four beveled wooden planks side-by-side
            float plankW = 0.205f;
            for (int i = 0; i < 4; i++)
            {
                float x = -0.33f + i * 0.22f;
                Color tint = (i % 2 == 0) ? Color.white : new Color(0.92f, 0.90f, 0.88f);
                b.AddBox(new Vector3(x, -0.075f, 0f), new Vector3(plankW, 0.15f, 0.88f),
                    tint, tint * 0.90f, tint * 0.75f);
            }

            // Two underside cross-beams
            b.AddBox(new Vector3(0f, -0.18f, -0.26f), new Vector3(0.90f, 0.09f, 0.12f),
                new Color(0.82f, 0.78f, 0.74f), new Color(0.78f, 0.74f, 0.70f), new Color(0.65f, 0.60f, 0.56f));
            b.AddBox(new Vector3(0f, -0.18f, 0.26f), new Vector3(0.90f, 0.09f, 0.12f),
                new Color(0.82f, 0.78f, 0.74f), new Color(0.78f, 0.74f, 0.70f), new Color(0.65f, 0.60f, 0.56f));

            // 4 corner mooring posts
            float px = 0.36f;
            float pz = 0.36f;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    b.AddCylinder(new Vector3(sx * px, 0.08f, sz * pz), 0.055f, 0.048f, 0.30f, 6,
                        new Color(0.92f, 0.88f, 0.84f), new Color(0.84f, 0.78f, 0.72f));
                }
            }

            return b.ToMesh("Tidewalk_RaftDeck");
        }

        /// <summary>
        /// Rope tie bands wrapped around the raft posts & perimeter.
        /// </summary>
        public static Mesh BuildRaftRopeMesh()
        {
            var b = new Builder();
            float r = 0.36f;
            b.AddBox(new Vector3(0f, 0.12f, r), new Vector3(0.72f, 0.032f, 0.032f), Color.white, Color.white, Color.white);
            b.AddBox(new Vector3(0f, 0.12f, -r), new Vector3(0.72f, 0.032f, 0.032f), Color.white, Color.white, Color.white);
            b.AddBox(new Vector3(r, 0.12f, 0f), new Vector3(0.032f, 0.032f, 0.72f), Color.white, Color.white, Color.white);
            b.AddBox(new Vector3(-r, 0.12f, 0f), new Vector3(0.032f, 0.032f, 0.72f), Color.white, Color.white, Color.white);
            return b.ToMesh("Tidewalk_RaftRope");
        }

        /// <summary>
        /// Sacred curved Moorish/temple Goal Arch with circular stepped dais, twin fluted octagonal
        /// columns, true curved semi-circular arch vault, keystone, dome cupola, and finial spire.
        /// Rests cleanly on local y = 0.
        /// </summary>
        public static Mesh BuildGoalArchMesh()
        {
            var b = new Builder();

            // Stepped circular marble dais platform
            b.AddCylinder(new Vector3(0f, 0.03f, 0f), 0.48f, 0.46f, 0.06f, 16,
                Color.white, new Color(0.92f, 0.90f, 0.96f));
            b.AddCylinder(new Vector3(0f, 0.075f, 0f), 0.40f, 0.39f, 0.035f, 16,
                new Color(1.0f, 0.98f, 0.96f), new Color(0.90f, 0.87f, 0.94f));

            // Twin slender fluted octagonal columns with plinth bases and stepped capitals
            for (int side = -1; side <= 1; side += 2)
            {
                float cx = side * 0.27f;
                // Plinth base
                b.AddBox(new Vector3(cx, 0.14f, 0f), new Vector3(0.18f, 0.10f, 0.24f),
                    Color.white, new Color(0.95f, 0.92f, 0.97f), new Color(0.84f, 0.82f, 0.90f));
                // Slender column shaft
                b.AddCylinder(new Vector3(cx, 0.52f, 0f), 0.072f, 0.066f, 0.68f, 8,
                    Color.white, new Color(0.96f, 0.94f, 0.98f));
                // Stepped capital collar
                b.AddBox(new Vector3(cx, 0.89f, 0f), new Vector3(0.18f, 0.07f, 0.23f),
                    Color.white, new Color(0.98f, 0.96f, 0.99f), new Color(0.86f, 0.84f, 0.92f));
            }

            // True curved semi-circular arch vault (14 sculpted wedge voussoirs!)
            int segs = 14;
            float archCenterY = 0.92f;
            float innerR = 0.205f;
            float outerR = 0.355f;
            float halfDepth = 0.115f;

            for (int i = 0; i < segs; i++)
            {
                float a0 = Mathf.PI * (i / (float)segs);
                float a1 = Mathf.PI * ((i + 1) / (float)segs);
                bool isKeystone = (i == segs / 2 - 1 || i == segs / 2);
                float oR = isKeystone ? outerR + 0.035f : outerR;
                float hd = isKeystone ? halfDepth + 0.02f : halfDepth;

                Vector3 i0F = new Vector3(Mathf.Cos(a0) * innerR, archCenterY + Mathf.Sin(a0) * innerR, -hd);
                Vector3 i1F = new Vector3(Mathf.Cos(a1) * innerR, archCenterY + Mathf.Sin(a1) * innerR, -hd);
                Vector3 o0F = new Vector3(Mathf.Cos(a0) * oR, archCenterY + Mathf.Sin(a0) * oR, -hd);
                Vector3 o1F = new Vector3(Mathf.Cos(a1) * oR, archCenterY + Mathf.Sin(a1) * oR, -hd);

                Vector3 i0B = new Vector3(i0F.x, i0F.y, hd);
                Vector3 i1B = new Vector3(i1F.x, i1F.y, hd);
                Vector3 o0B = new Vector3(o0F.x, o0F.y, hd);
                Vector3 o1B = new Vector3(o1F.x, o1F.y, hd);

                Color faceCol = isKeystone ? Color.white : new Color(0.97f, 0.95f, 0.99f);
                Color outerCol = new Color(0.99f, 0.97f, 1.0f);
                Color soffitCol = new Color(0.86f, 0.83f, 0.92f);

                // Front face (faces camera -Z)
                b.AddQuad(i0F, i1F, o1F, o0F, faceCol);
                // Back face (faces +Z)
                b.AddQuad(o0B, o1B, i1B, i0B, faceCol * 0.95f);
                // Outer rim (outward normal)
                b.AddQuad(o0F, o1F, o1B, o0B, outerCol);
                // Inner arch soffit (inward toward portal)
                b.AddQuad(i0B, i1B, i1F, i0F, soffitCol);
            }

            // Sculpted small lotus cupola dome resting gracefully atop the arch crown
            float domeBaseY = archCenterY + outerR + 0.02f;
            b.AddCylinder(new Vector3(0f, domeBaseY + 0.04f, 0f), 0.14f, 0.11f, 0.08f, 12,
                Color.white, new Color(0.96f, 0.93f, 0.98f));
            b.AddCylinder(new Vector3(0f, domeBaseY + 0.12f, 0f), 0.115f, 0.055f, 0.09f, 12,
                Color.white, new Color(0.99f, 0.97f, 1.0f));

            // Twin flanking low courtyard brazier pedestals
            for (int side = -1; side <= 1; side += 2)
            {
                float bx = side * 0.37f;
                b.AddCylinder(new Vector3(bx, 0.14f, -0.22f), 0.055f, 0.042f, 0.14f, 8,
                    Color.white, new Color(0.92f, 0.89f, 0.95f));
                b.AddCylinder(new Vector3(bx, 0.225f, -0.22f), 0.048f, 0.068f, 0.04f, 8,
                    Color.white, new Color(0.96f, 0.93f, 0.98f));
            }

            return b.ToMesh("Tidewalk_GoalArch");
        }

        /// <summary>
        /// Exact curved semi-circular portal veil fitting cleanly inside the GoalArch opening.
        /// </summary>
        public static Mesh BuildGoalPortalMesh()
        {
            var mesh = new Mesh { name = "Tidewalk_GoalPortal" };
            var verts = new List<Vector3>(36);
            var norms = new List<Vector3>(36);
            var uvs = new List<Vector2>(36);
            var tris = new List<int>(64);

            float r = 0.215f;
            float baseY = 0.09f;
            float archY = 0.92f;
            int arcSegs = 14;

            // Rectangular lower portal
            verts.Add(new Vector3(-r, baseY, 0f)); uvs.Add(new Vector2(0f, 0f)); norms.Add(Vector3.back);
            verts.Add(new Vector3( r, baseY, 0f)); uvs.Add(new Vector2(1f, 0f)); norms.Add(Vector3.back);
            verts.Add(new Vector3( r, archY, 0f)); uvs.Add(new Vector2(1f, 0.78f)); norms.Add(Vector3.back);
            verts.Add(new Vector3(-r, archY, 0f)); uvs.Add(new Vector2(0f, 0.78f)); norms.Add(Vector3.back);
            tris.Add(0); tris.Add(3); tris.Add(2);
            tris.Add(0); tris.Add(2); tris.Add(1);

            // Curved upper arch fan
            int centerIdx = verts.Count;
            verts.Add(new Vector3(0f, archY, 0f)); uvs.Add(new Vector2(0.5f, 0.78f)); norms.Add(Vector3.back);
            for (int i = 0; i <= arcSegs; i++)
            {
                float a = Mathf.PI * (i / (float)arcSegs);
                float px = Mathf.Cos(a) * r;
                float py = archY + Mathf.Sin(a) * r;
                verts.Add(new Vector3(px, py, 0f));
                uvs.Add(new Vector2(0.5f + Mathf.Cos(a) * 0.5f, 0.78f + Mathf.Sin(a) * 0.22f));
                norms.Add(Vector3.back);
            }
            for (int i = 0; i < arcSegs; i++)
            {
                tris.Add(centerIdx);
                tris.Add(centerIdx + 1 + i + 1);
                tris.Add(centerIdx + 1 + i);
            }

            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Thin delicate golden sacred halo ring rotating slowly behind the Goal Arch crown (double-sided).
        /// </summary>
        public static Mesh BuildGoalHaloMesh(float radius = 0.48f, float thickness = 0.025f, int segs = 32)
        {
            var b = new Builder();
            for (int i = 0; i < segs; i++)
            {
                float a0 = (i / (float)segs) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)segs) * Mathf.PI * 2f;
                float rIn = radius - thickness;
                float rOut = radius + thickness;

                Vector3 i0 = new Vector3(Mathf.Cos(a0) * rIn, Mathf.Sin(a0) * rIn, 0f);
                Vector3 i1 = new Vector3(Mathf.Cos(a1) * rIn, Mathf.Sin(a1) * rIn, 0f);
                Vector3 o0 = new Vector3(Mathf.Cos(a0) * rOut, Mathf.Sin(a0) * rOut, 0f);
                Vector3 o1 = new Vector3(Mathf.Cos(a1) * rOut, Mathf.Sin(a1) * rOut, 0f);
                // Front face (-Z toward camera) and back face (+Z)
                b.AddQuad(i0, i1, o1, o0, Color.white);
                b.AddQuad(o0, o1, i1, i0, new Color(0.95f, 0.92f, 0.88f));
            }
            return b.ToMesh("Tidewalk_GoalHalo");
        }

        /// <summary>
        /// Slender golden spire finial crowning the Goal cupola dome.
        /// </summary>
        public static Mesh BuildGoalSpireMesh()
        {
            var b = new Builder();
            b.AddCylinder(new Vector3(0f, 0.04f, 0f), 0.048f, 0.024f, 0.08f, 8, Color.white, Color.white);
            b.AddCylinder(new Vector3(0f, 0.16f, 0f), 0.028f, 0.004f, 0.18f, 8, Color.white, Color.white);
            return b.ToMesh("Tidewalk_GoalSpire");
        }

        /// <summary>
        /// Graceful flared pleated cloak/robe for the pilgrim traveler (feet at local y = 0).
        /// Replaces the old plain cone silhouette with flowing Monument-Valley × Journey elegance.
        /// </summary>
        public static Mesh BuildTravelerRobeMesh()
        {
            var b = new Builder();
            int sides = 16;
            float[] ys = { 0.01f, 0.18f, 0.36f, 0.50f };
            float[] rs = { 0.205f, 0.150f, 0.108f, 0.068f };

            for (int ring = 0; ring < ys.Length - 1; ring++)
            {
                float y0 = ys[ring];
                float y1 = ys[ring + 1];
                float r0 = rs[ring];
                float r1 = rs[ring + 1];
                Color colA = Color.Lerp(new Color(0.84f, 0.80f, 0.78f), Color.white, ring / 2.2f);

                for (int i = 0; i < sides; i++)
                {
                    float a0 = (i / (float)sides) * Mathf.PI * 2f;
                    float a1 = ((i + 1) / (float)sides) * Mathf.PI * 2f;
                    // Gentle vertical cloth pleats
                    float pleat0 = 1f + Mathf.Cos(a0 * 4f) * (ring == 0 ? 0.08f : 0.03f);
                    float pleat1 = 1f + Mathf.Cos(a1 * 4f) * (ring == 0 ? 0.08f : 0.03f);

                    Vector3 b0 = new Vector3(Mathf.Cos(a0) * r0 * pleat0, y0, Mathf.Sin(a0) * r0 * pleat0);
                    Vector3 b1 = new Vector3(Mathf.Cos(a1) * r0 * pleat1, y0, Mathf.Sin(a1) * r0 * pleat1);
                    Vector3 t0 = new Vector3(Mathf.Cos(a0) * r1, y1, Mathf.Sin(a0) * r1);
                    Vector3 t1 = new Vector3(Mathf.Cos(a1) * r1, y1, Mathf.Sin(a1) * r1);
                    b.AddQuad(b0, t0, t1, b1, colA);
                }
            }

            return b.ToMesh("Tidewalk_TravelerRobe");
        }

        /// <summary>
        /// Sculpted pilgrim shoulder mantle/shawl with graceful curved drapery (leaves ivory skirt visible).
        /// </summary>
        public static Mesh BuildTravelerCapeMesh()
        {
            var b = new Builder();
            int sides = 16;
            float[] ys = { 0.36f, 0.455f, 0.53f };
            float[] rs = { 0.165f, 0.140f, 0.078f };

            for (int ring = 0; ring < ys.Length - 1; ring++)
            {
                float y0 = ys[ring];
                float y1 = ys[ring + 1];
                float r0 = rs[ring];
                float r1 = rs[ring + 1];
                Color col = Color.Lerp(new Color(0.90f, 0.82f, 0.80f), Color.white, ring * 0.6f);

                for (int i = 0; i < sides; i++)
                {
                    float a0 = (i / (float)sides) * Mathf.PI * 2f;
                    float a1 = ((i + 1) / (float)sides) * Mathf.PI * 2f;
                    // Graceful longer drape sweeping across the back (-Z) while showing white robe in front
                    float drop0 = (ring == 0) ? Mathf.Max(0f, -Mathf.Sin(a0)) * -0.10f : 0f;
                    float drop1 = (ring == 0) ? Mathf.Max(0f, -Mathf.Sin(a1)) * -0.10f : 0f;
                    float rise0 = (ring == 0) ? Mathf.Max(0f, Mathf.Sin(a0)) * 0.06f : 0f;
                    float rise1 = (ring == 0) ? Mathf.Max(0f, Mathf.Sin(a1)) * 0.06f : 0f;

                    Vector3 b0 = new Vector3(Mathf.Cos(a0) * r0, y0 + drop0 + rise0, Mathf.Sin(a0) * r0);
                    Vector3 b1 = new Vector3(Mathf.Cos(a1) * r0, y0 + drop1 + rise1, Mathf.Sin(a1) * r0);
                    Vector3 t0 = new Vector3(Mathf.Cos(a0) * r1, y1, Mathf.Sin(a0) * r1);
                    Vector3 t1 = new Vector3(Mathf.Cos(a1) * r1, y1, Mathf.Sin(a1) * r1);
                    b.AddQuad(b0, t0, t1, b1, col);
                }
            }

            return b.ToMesh("Tidewalk_TravelerCape");
        }

        /// <summary>
        /// Iconic wide-brimmed gently curved conical pilgrim hat (classic serene traveler silhouette).
        /// </summary>
        public static Mesh BuildTravelerHatMesh()
        {
            var b = new Builder();
            // Wide gentle sun-brim
            b.AddCylinder(new Vector3(0f, 0.01f, 0f), 0.215f, 0.140f, 0.042f, 16,
                Color.white, new Color(0.95f, 0.92f, 0.90f));
            // Curved tapered crown
            b.AddCylinder(new Vector3(0f, 0.075f, 0f), 0.140f, 0.062f, 0.098f, 14,
                Color.white, new Color(0.98f, 0.95f, 0.92f));
            // Graceful peaked tip tilted subtly backward
            b.AddCylinder(new Vector3(0f, 0.165f, -0.022f), 0.062f, 0.008f, 0.100f, 12,
                Color.white, Color.white);
            return b.ToMesh("Tidewalk_TravelerHat");
        }

        /// <summary>
        /// Flowing silk scarf ribbon tail that sways softly behind the traveler.
        /// </summary>
        public static Mesh BuildTravelerScarfTailMesh()
        {
            var b = new Builder();
            b.AddBox(new Vector3(0f, -0.06f, -0.08f), new Vector3(0.085f, 0.025f, 0.16f),
                Color.white, new Color(0.95f, 0.88f, 0.88f), new Color(0.84f, 0.76f, 0.78f));
            b.AddBox(new Vector3(0.02f, -0.14f, -0.19f), new Vector3(0.065f, 0.022f, 0.15f),
                new Color(0.96f, 0.90f, 0.90f), new Color(0.90f, 0.82f, 0.82f), new Color(0.80f, 0.72f, 0.74f));
            return b.ToMesh("Tidewalk_TravelerScarfTail");
        }

        /// <summary>
        /// High-subdivision water plane covering surrounding horizon gracefully.
        /// </summary>
        public static Mesh BuildWaterPlaneMesh(float size = 48f, int subdivisions = 24)
        {
            var mesh = new Mesh { name = "Tidewalk_WaterPlane" };
            int row = subdivisions + 1;
            var verts = new Vector3[row * row];
            var norms = new Vector3[row * row];
            var uvs = new Vector2[row * row];
            var tris = new int[subdivisions * subdivisions * 6];

            float half = size * 0.5f;
            float step = size / subdivisions;

            for (int z = 0; z < row; z++)
            {
                for (int x = 0; x < row; x++)
                {
                    int idx = z * row + x;
                    verts[idx] = new Vector3(-half + x * step, 0f, -half + z * step);
                    norms[idx] = Vector3.up;
                    uvs[idx] = new Vector2(x / (float)subdivisions, z / (float)subdivisions);
                }
            }

            int ti = 0;
            for (int z = 0; z < subdivisions; z++)
            {
                for (int x = 0; x < subdivisions; x++)
                {
                    int a = z * row + x;
                    int b = a + 1;
                    int c = a + row;
                    int d = c + 1;
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = b;
                    tris[ti++] = b; tris[ti++] = c; tris[ti++] = d;
                }
            }

            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
