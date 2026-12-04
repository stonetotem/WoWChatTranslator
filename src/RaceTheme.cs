using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace WowChatTranslator
{
    public class RaceThemeSpec
    {
        public string Id { get; set; }
        public string DisplayName { get; set; }
        public string Subtitle { get; set; }
        public bool HasOrnamentalMask { get; set; }

        // Paleta del marco y botones
        public Color PrimaryMetal { get; set; }
        public Color SecondaryAccent { get; set; }
        public Color GlowAccent { get; set; }
        public Color HeaderBg { get; set; }
        public Color HeaderTitleColor { get; set; }
        public Color ButtonBg { get; set; }
        public Color ButtonHoverBg { get; set; }
        public Color ChipBg { get; set; }
        public Color ChipBorder { get; set; }
        public Color ChipText { get; set; }
        public Color InputActiveBg { get; set; }
        public Color SendButtonBg { get; set; }

        // Paleta del chat traducido
        public Color ChannelColor { get; set; }
        public Color SpeakerColor { get; set; }
        public Color TimestampColor { get; set; }
        public Color MessageColor { get; set; }
        public Color SubLineColor { get; set; }
    }

    /// <summary>
    /// Máscaras visuales 100% vectoriales (ultraligeras) con emblemas representativos por raza de WoW:
    /// Tauren (Tótems), Orco (Hachas), No-muerto (Calavera y huesos), Cielonato (Nubes) y Troll (Vudú).
    /// </summary>
    public static class RaceThemeCatalog
    {
        private static readonly Color DarkBacking = Color.FromArgb(14, 15, 19);

        public static readonly List<RaceThemeSpec> All = new List<RaceThemeSpec>
        {
            new RaceThemeSpec
            {
                Id = "classic",
                DisplayName = "Clásico (Sin máscara)",
                Subtitle = "Minimalista limpio",
                HasOrnamentalMask = false,
                PrimaryMetal = Color.FromArgb(145, 120, 68),
                SecondaryAccent = Color.FromArgb(75, 165, 255),
                GlowAccent = Color.FromArgb(235, 206, 130),
                HeaderBg = Color.FromArgb(24, 29, 39),
                HeaderTitleColor = Color.FromArgb(235, 206, 130),
                ButtonBg = Color.FromArgb(35, 42, 56),
                ButtonHoverBg = Color.FromArgb(52, 62, 82),
                ChipBg = Color.FromArgb(28, 38, 56),
                ChipBorder = Color.FromArgb(66, 92, 130),
                ChipText = Color.FromArgb(195, 228, 255),
                InputActiveBg = Color.FromArgb(20, 24, 34),
                SendButtonBg = Color.FromArgb(46, 108, 190),
                ChannelColor = Color.FromArgb(255, 214, 110),
                SpeakerColor = Color.FromArgb(125, 205, 255),
                TimestampColor = Color.FromArgb(185, 195, 210),
                MessageColor = Color.FromArgb(250, 252, 255),
                SubLineColor = Color.FromArgb(190, 198, 212)
            },
            new RaceThemeSpec
            {
                Id = "tauren",
                DisplayName = "Tauren — Tótems de Mulgore",
                Subtitle = "Tótems tallados, cuernos y turquesa tribal",
                HasOrnamentalMask = true,
                PrimaryMetal = Color.FromArgb(188, 134, 72),
                SecondaryAccent = Color.FromArgb(124, 74, 42),
                GlowAccent = Color.FromArgb(72, 218, 198),
                HeaderBg = Color.FromArgb(38, 26, 19),
                HeaderTitleColor = Color.FromArgb(242, 198, 128),
                ButtonBg = Color.FromArgb(58, 39, 27),
                ButtonHoverBg = Color.FromArgb(84, 56, 38),
                ChipBg = Color.FromArgb(44, 31, 22),
                ChipBorder = Color.FromArgb(158, 110, 62),
                ChipText = Color.FromArgb(245, 224, 188),
                InputActiveBg = Color.FromArgb(32, 22, 16),
                SendButtonBg = Color.FromArgb(152, 92, 42),
                ChannelColor = Color.FromArgb(246, 186, 98),
                SpeakerColor = Color.FromArgb(95, 224, 205),
                TimestampColor = Color.FromArgb(198, 178, 152),
                MessageColor = Color.FromArgb(255, 248, 236),
                SubLineColor = Color.FromArgb(202, 186, 164)
            },
            new RaceThemeSpec
            {
                Id = "orc",
                DisplayName = "Orco — Hachas de Orgrimmar",
                Subtitle = "Hachas de guerra, hierro remachado y rojo Horda",
                HasOrnamentalMask = true,
                PrimaryMetal = Color.FromArgb(158, 166, 178),
                SecondaryAccent = Color.FromArgb(192, 38, 38),
                GlowAccent = Color.FromArgb(246, 102, 58),
                HeaderBg = Color.FromArgb(34, 18, 18),
                HeaderTitleColor = Color.FromArgb(248, 118, 96),
                ButtonBg = Color.FromArgb(54, 28, 28),
                ButtonHoverBg = Color.FromArgb(82, 38, 38),
                ChipBg = Color.FromArgb(44, 22, 22),
                ChipBorder = Color.FromArgb(172, 48, 44),
                ChipText = Color.FromArgb(255, 214, 202),
                InputActiveBg = Color.FromArgb(28, 16, 16),
                SendButtonBg = Color.FromArgb(176, 40, 36),
                ChannelColor = Color.FromArgb(255, 118, 92),
                SpeakerColor = Color.FromArgb(255, 198, 110),
                TimestampColor = Color.FromArgb(188, 168, 168),
                MessageColor = Color.FromArgb(255, 246, 244),
                SubLineColor = Color.FromArgb(204, 182, 178)
            },
            new RaceThemeSpec
            {
                Id = "undead",
                DisplayName = "No-muerto — Cráneo de Entrañas",
                Subtitle = "Calavera, huesos cruzados y añublo verde",
                HasOrnamentalMask = true,
                PrimaryMetal = Color.FromArgb(124, 102, 158),
                SecondaryAccent = Color.FromArgb(72, 44, 98),
                GlowAccent = Color.FromArgb(124, 244, 86),
                HeaderBg = Color.FromArgb(25, 18, 34),
                HeaderTitleColor = Color.FromArgb(148, 246, 114),
                ButtonBg = Color.FromArgb(42, 30, 56),
                ButtonHoverBg = Color.FromArgb(62, 44, 82),
                ChipBg = Color.FromArgb(32, 23, 44),
                ChipBorder = Color.FromArgb(108, 196, 82),
                ChipText = Color.FromArgb(204, 250, 186),
                InputActiveBg = Color.FromArgb(22, 16, 30),
                SendButtonBg = Color.FromArgb(84, 154, 58),
                ChannelColor = Color.FromArgb(136, 244, 102),
                SpeakerColor = Color.FromArgb(196, 154, 255),
                TimestampColor = Color.FromArgb(172, 164, 192),
                MessageColor = Color.FromArgb(244, 252, 242),
                SubLineColor = Color.FromArgb(182, 192, 180)
            },
            new RaceThemeSpec
            {
                Id = "skyborne",
                DisplayName = "Cielonato — Nubes del Muro Celeste",
                Subtitle = "Nubes elementales, filigrana dorada y viento cian",
                HasOrnamentalMask = true,
                PrimaryMetal = Color.FromArgb(238, 214, 148),
                SecondaryAccent = Color.FromArgb(64, 168, 218),
                GlowAccent = Color.FromArgb(132, 240, 255),
                HeaderBg = Color.FromArgb(16, 30, 44),
                HeaderTitleColor = Color.FromArgb(156, 240, 255),
                ButtonBg = Color.FromArgb(26, 48, 68),
                ButtonHoverBg = Color.FromArgb(38, 70, 98),
                ChipBg = Color.FromArgb(20, 38, 56),
                ChipBorder = Color.FromArgb(110, 206, 234),
                ChipText = Color.FromArgb(216, 248, 255),
                InputActiveBg = Color.FromArgb(14, 26, 40),
                SendButtonBg = Color.FromArgb(44, 146, 196),
                ChannelColor = Color.FromArgb(248, 224, 148),
                SpeakerColor = Color.FromArgb(126, 236, 255),
                TimestampColor = Color.FromArgb(172, 204, 220),
                MessageColor = Color.FromArgb(246, 253, 255),
                SubLineColor = Color.FromArgb(184, 214, 228)
            },
            new RaceThemeSpec
            {
                Id = "troll",
                DisplayName = "Troll — Vudú Lanza Negra",
                Subtitle = "Máscara vudú, plumas, frascos mojo y colmillos",
                HasOrnamentalMask = true,
                PrimaryMetal = Color.FromArgb(222, 178, 74),
                SecondaryAccent = Color.FromArgb(32, 130, 114),
                GlowAccent = Color.FromArgb(64, 242, 198),
                HeaderBg = Color.FromArgb(17, 34, 34),
                HeaderTitleColor = Color.FromArgb(92, 240, 204),
                ButtonBg = Color.FromArgb(26, 54, 52),
                ButtonHoverBg = Color.FromArgb(38, 76, 72),
                ChipBg = Color.FromArgb(22, 46, 44),
                ChipBorder = Color.FromArgb(196, 154, 62),
                ChipText = Color.FromArgb(210, 252, 238),
                InputActiveBg = Color.FromArgb(15, 30, 30),
                SendButtonBg = Color.FromArgb(34, 142, 120),
                ChannelColor = Color.FromArgb(244, 198, 86),
                SpeakerColor = Color.FromArgb(72, 238, 198),
                TimestampColor = Color.FromArgb(168, 198, 192),
                MessageColor = Color.FromArgb(244, 255, 250),
                SubLineColor = Color.FromArgb(180, 208, 200)
            }
        };

        public static RaceThemeSpec GetById(string id)
        {
            if (!string.IsNullOrWhiteSpace(id))
            {
                foreach (var t in All)
                {
                    if (string.Equals(t.Id, id.Trim(), StringComparison.OrdinalIgnoreCase))
                    {
                        return t;
                    }
                }
            }
            return All[0];
        }

        public static void DrawRaceMaskOverlay(Graphics g, Rectangle bounds, RaceThemeSpec theme, bool compact)
        {
            if (g == null || theme == null || !theme.HasOrnamentalMask) return;
            if (bounds.Width < 120 || bounds.Height < 80) return;

            SmoothingMode oldMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            try
            {
                int l = bounds.Left + 4;
                int t = bounds.Top + 4;
                int r = bounds.Right - 5;
                int b = bounds.Bottom - 5;
                int cx = (l + r) / 2;

                switch (theme.Id)
                {
                    case "tauren":
                        DrawTaurenMask(g, l, t, r, b, cx, theme, compact);
                        break;
                    case "orc":
                        DrawOrcMask(g, l, t, r, b, cx, theme, compact);
                        break;
                    case "undead":
                        DrawUndeadMask(g, l, t, r, b, cx, theme, compact);
                        break;
                    case "skyborne":
                        DrawSkyborneMask(g, l, t, r, b, cx, theme, compact);
                        break;
                    case "troll":
                        DrawTrollMask(g, l, t, r, b, cx, theme, compact);
                        break;
                }
            }
            finally
            {
                g.SmoothingMode = oldMode;
            }
        }

        // =========================================================================
        // 1. TAUREN: Tótems tallados laterales + cresta totémica con cuernos
        // =========================================================================
        private static void DrawTaurenMask(Graphics g, int l, int t, int r, int b, int cx, RaceThemeSpec th, bool compact)
        {
            DrawFramedEdge(g, l, t, r, b, th.PrimaryMetal, th.SecondaryAccent, 2f);

            // Tótems tallados de madera en las esquinas superiores izquierda y derecha
            DrawTotemPillar(g, l + 10, t + 4, th, true);
            DrawTotemPillar(g, r - 10, t + 4, th, false);

            // Soportes tribales inferiores con gemas turquesa
            DrawCornerBracket(g, l, b, 1, -1, 22, th.PrimaryMetal, 2.4f);
            DrawCornerBracket(g, r, b, -1, -1, 22, th.PrimaryMetal, 2.4f);
            DrawDiamondGem(g, l + 9, b - 9, 4f, th.GlowAccent, th.PrimaryMetal);
            DrawDiamondGem(g, r - 9, b - 9, 4f, th.GlowAccent, th.PrimaryMetal);

            // Cresta central superior: cabeza de tótem Tauren con cuernos y plumas
            if (!compact)
            {
                // Cuernos curvos
                DrawOutlinedCurve(g, new[] { new PointF(cx - 28, t + 2), new PointF(cx - 18, t + 11), new PointF(cx - 8, t + 11) }, Color.FromArgb(242, 228, 198), 3.0f);
                DrawOutlinedCurve(g, new[] { new PointF(cx + 28, t + 2), new PointF(cx + 18, t + 11), new PointF(cx + 8, t + 11) }, Color.FromArgb(242, 228, 198), 3.0f);

                // Cuerpo del tótem central
                PointF[] body = new[]
                {
                    new PointF(cx - 10, t + 3),
                    new PointF(cx + 10, t + 3),
                    new PointF(cx + 8, t + 24),
                    new PointF(cx, t + 27),
                    new PointF(cx - 8, t + 24)
                };
                DrawFilledPolygonOutlined(g, body, th.SecondaryAccent, th.PrimaryMetal, 1.7f);

                // Bandas tribales y ojos del tótem
                using (var pen = new Pen(th.PrimaryMetal, 1.3f))
                {
                    g.DrawLine(pen, cx - 8, t + 15, cx + 8, t + 15);
                    g.DrawLine(pen, cx - 6, t + 20, cx + 6, t + 20);
                }
                DrawRivet(g, cx - 3.5f, t + 9.5f, 1.9f, th.GlowAccent);
                DrawRivet(g, cx + 3.5f, t + 9.5f, 1.9f, th.GlowAccent);
                DrawDiamondGem(g, cx, t + 18, 2.8f, th.GlowAccent, th.PrimaryMetal);
            }
        }

        private static void DrawTotemPillar(Graphics g, float cx, float topY, RaceThemeSpec th, bool leftSide)
        {
            // Alas laterales talladas del tótem
            float dir = leftSide ? 1f : -1f;
            PointF[] wing = new[]
            {
                new PointF(cx + dir * 4, topY + 6),
                new PointF(cx + dir * 16, topY + 3),
                new PointF(cx + dir * 13, topY + 12),
                new PointF(cx + dir * 4, topY + 14)
            };
            DrawFilledPolygonOutlined(g, wing, th.PrimaryMetal, th.SecondaryAccent, 1.3f);

            // Pilar vertical tallado del tótem (3 segmentos)
            PointF[] pillar = new[]
            {
                new PointF(cx - 5, topY + 1),
                new PointF(cx + 5, topY + 1),
                new PointF(cx + 5, topY + 34),
                new PointF(cx - 5, topY + 34)
            };
            DrawFilledPolygonOutlined(g, pillar, th.SecondaryAccent, th.PrimaryMetal, 1.5f);

            // Tallados y ojo turquesa en el tótem
            using (var pen = new Pen(th.PrimaryMetal, 1.3f))
            {
                g.DrawLine(pen, cx - 4, topY + 12, cx + 4, topY + 12);
                g.DrawLine(pen, cx - 4, topY + 23, cx + 4, topY + 23);
            }
            DrawRivet(g, cx, topY + 7, 1.8f, th.GlowAccent);
            DrawDiamondGem(g, cx, topY + 17.5f, 2.8f, th.GlowAccent, th.PrimaryMetal);
            DrawRivet(g, cx, topY + 28.5f, 1.7f, Color.FromArgb(242, 198, 128));
        }

        // =========================================================================
        // 2. ORCO: Hachas de guerra cruzadas + placas remachadas Horda
        // =========================================================================
        private static void DrawOrcMask(Graphics g, int l, int t, int r, int b, int cx, RaceThemeSpec th, bool compact)
        {
            DrawFramedEdge(g, l, t, r, b, th.SecondaryAccent, th.PrimaryMetal, 2.2f);

            // Esquinas metálicas con púas y remaches
            DrawSpike(g, l + 1, t + 1, l + 24, t + 1, l + 1, t + 24, th.PrimaryMetal, th.SecondaryAccent);
            DrawSpike(g, r - 1, t + 1, r - 24, t + 1, r - 1, t + 24, th.PrimaryMetal, th.SecondaryAccent);
            DrawSpike(g, l + 1, b - 1, l + 22, b - 1, l + 1, b - 22, th.PrimaryMetal, th.SecondaryAccent);
            DrawSpike(g, r - 1, b - 1, r - 22, b - 1, r - 1, b - 22, th.PrimaryMetal, th.SecondaryAccent);

            DrawRivet(g, l + 7, t + 7, 2.3f, th.GlowAccent);
            DrawRivet(g, r - 7, t + 7, 2.3f, th.GlowAccent);
            DrawRivet(g, l + 7, b - 7, 2.1f, th.GlowAccent);
            DrawRivet(g, r - 7, b - 7, 2.1f, th.GlowAccent);

            // Emblema superior central: HACHAS DE GUERRA ORCAS CRUZADAS
            if (!compact)
            {
                DrawCrossedBattleAxes(g, cx, t + 15, th);
            }
        }

        private static void DrawCrossedBattleAxes(Graphics g, float cx, float cy, RaceThemeSpec th)
        {
            Color handleWood = Color.FromArgb(136, 86, 46);
            Color bladeEdge = Color.FromArgb(228, 234, 242);

            // Mangos cruzados en X
            DrawOutlinedLine(g, cx - 18, cy + 11, cx + 18, cy - 11, handleWood, 3.0f);
            DrawOutlinedLine(g, cx + 18, cy + 11, cx - 18, cy - 11, handleWood, 3.0f);

            // Filo izquierdo (hacha inclinada hacia arriba-izquierda)
            PointF[] leftBlade = new[]
            {
                new PointF(cx - 10, cy - 5),
                new PointF(cx - 21, cy - 12),
                new PointF(cx - 25, cy - 3),
                new PointF(cx - 19, cy + 5),
                new PointF(cx - 9, cy + 1)
            };
            DrawFilledPolygonOutlined(g, leftBlade, th.PrimaryMetal, bladeEdge, 1.5f);

            // Filo derecho (hacha inclinada hacia arriba-derecha)
            PointF[] rightBlade = new[]
            {
                new PointF(cx + 10, cy - 5),
                new PointF(cx + 21, cy - 12),
                new PointF(cx + 25, cy - 3),
                new PointF(cx + 19, cy + 5),
                new PointF(cx + 9, cy + 1)
            };
            DrawFilledPolygonOutlined(g, rightBlade, th.PrimaryMetal, bladeEdge, 1.5f);

            // Escudo central Horda uniendo las hachas
            PointF[] centerBoss = new[]
            {
                new PointF(cx, cy - 8),
                new PointF(cx + 8, cy),
                new PointF(cx, cy + 8),
                new PointF(cx - 8, cy)
            };
            DrawFilledPolygonOutlined(g, centerBoss, th.SecondaryAccent, th.PrimaryMetal, 1.6f);
            DrawRivet(g, cx, cy, 2.3f, th.GlowAccent);
        }

        // =========================================================================
        // 3. NO-MUERTO: Calavera con ojos añublo + huesos cruzados + hierro gótico
        // =========================================================================
        private static void DrawUndeadMask(Graphics g, int l, int t, int r, int b, int cx, RaceThemeSpec th, bool compact)
        {
            DrawFramedEdge(g, l, t, r, b, th.PrimaryMetal, th.SecondaryAccent, 1.9f);

            // Esquinas góticas + huesitos pequeños en esquinas superiores
            DrawGothicCorner(g, l, t, 1, 1, th.PrimaryMetal, th.GlowAccent);
            DrawGothicCorner(g, r, t, -1, 1, th.PrimaryMetal, th.GlowAccent);
            DrawGothicCorner(g, l, b, 1, -1, th.PrimaryMetal, th.GlowAccent);
            DrawGothicCorner(g, r, b, -1, -1, th.PrimaryMetal, th.GlowAccent);

            // Emblema central superior: CALAVERA Y HUESOS CRUZADOS
            if (!compact)
            {
                DrawSkullAndCrossbones(g, cx, t + 14, th);
            }
        }

        private static void DrawSkullAndCrossbones(Graphics g, float cx, float cy, RaceThemeSpec th)
        {
            Color boneColor = Color.FromArgb(228, 224, 210);
            Color boneOutline = Color.FromArgb(150, 144, 132);

            // Huesos cruzados detrás del cráneo
            DrawBone(g, cx - 22, cy - 7, cx + 22, cy + 9, boneColor);
            DrawBone(g, cx + 22, cy - 7, cx - 22, cy + 9, boneColor);

            // Cráneo superior (óvalo) + mandíbula
            using (var dark = new SolidBrush(DarkBacking))
            using (var bone = new SolidBrush(boneColor))
            using (var rim = new Pen(boneOutline, 1.3f))
            {
                // Borde oscuro detrás de la calavera
                g.FillEllipse(dark, cx - 11.5f, cy - 11.5f, 23f, 19.5f);
                g.FillRectangle(dark, cx - 7.5f, cy + 2f, 15f, 9.5f);

                // Calavera hueso
                g.FillEllipse(bone, cx - 9.8f, cy - 9.8f, 19.6f, 16.5f);
                g.DrawEllipse(rim, cx - 9.8f, cy - 9.8f, 19.6f, 16.5f);

                // Mandíbula con dientes
                g.FillRectangle(bone, cx - 6f, cy + 2.5f, 12f, 7f);
                g.DrawRectangle(rim, cx - 6f, cy + 2.5f, 12f, 7f);
            }

            // Cuencas oculares oscuras con pupilas brillantes verde añublo
            using (var socket = new SolidBrush(DarkBacking))
            using (var glow = new SolidBrush(th.GlowAccent))
            using (var toothPen = new Pen(DarkBacking, 1.2f))
            {
                g.FillEllipse(socket, cx - 6.8f, cy - 4.2f, 5.2f, 4.6f);
                g.FillEllipse(socket, cx + 1.6f, cy - 4.2f, 5.2f, 4.6f);
                g.FillEllipse(glow, cx - 5.2f, cy - 2.9f, 2.4f, 2.4f);
                g.FillEllipse(glow, cx + 2.8f, cy - 2.9f, 2.4f, 2.4f);

                // Nariz triangular
                PointF[] nose = new[] { new PointF(cx, cy + 0.2f), new PointF(cx + 1.8f, cy + 3.2f), new PointF(cx - 1.8f, cy + 3.2f) };
                g.FillPolygon(socket, nose);

                // Líneas de dientes
                g.DrawLine(toothPen, cx - 2.8f, cy + 5.2f, cx - 2.8f, cy + 9.2f);
                g.DrawLine(toothPen, cx, cy + 5.2f, cx, cy + 9.2f);
                g.DrawLine(toothPen, cx + 2.8f, cy + 5.2f, cx + 2.8f, cy + 9.2f);
            }
        }

        private static void DrawBone(Graphics g, float x1, float y1, float x2, float y2, Color boneColor)
        {
            DrawOutlinedLine(g, x1, y1, x2, y2, boneColor, 2.8f);
            // Nudillos en los extremos del hueso
            float dx = x2 - x1;
            float dy = y2 - y1;
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 1f) return;
            float nx = -dy / len * 2.2f;
            float ny = dx / len * 2.2f;

            DrawRivet(g, x1 + nx, y1 + ny, 2.1f, boneColor);
            DrawRivet(g, x1 - nx, y1 - ny, 2.1f, boneColor);
            DrawRivet(g, x2 + nx, y2 + ny, 2.1f, boneColor);
            DrawRivet(g, x2 - nx, y2 - ny, 2.1f, boneColor);
        }

        // =========================================================================
        // 4. CIELONATO: Nubes celestes del Muro Celeste + alas doradas y viento
        // =========================================================================
        private static void DrawSkyborneMask(Graphics g, int l, int t, int r, int b, int cx, RaceThemeSpec th, bool compact)
        {
            DrawFramedEdge(g, l, t, r, b, th.PrimaryMetal, th.SecondaryAccent, 1.8f);

            // Pequeñas nubes celestes con brillo en las esquinas superiores
            DrawCelestialCloud(g, l + 20, t + 11, 0.72f, th);
            DrawCelestialCloud(g, r - 20, t + 11, 0.72f, th);

            // Curvas de viento en las esquinas inferiores
            DrawOutlinedCurve(g, new[] { new PointF(l + 2, b - 22), new PointF(l + 5, b - 5), new PointF(l + 28, b - 2) }, th.PrimaryMetal, 2.2f);
            DrawOutlinedCurve(g, new[] { new PointF(r - 2, b - 22), new PointF(r - 5, b - 5), new PointF(r - 28, b - 2) }, th.PrimaryMetal, 2.2f);
            DrawDiamondGem(g, l + 8, b - 8, 3.6f, th.GlowAccent, th.PrimaryMetal);
            DrawDiamondGem(g, r - 8, b - 8, 3.6f, th.GlowAccent, th.PrimaryMetal);

            // Emblema superior central: NUBE CELESTE CON FILIGRANA ALADA DE VIENTO
            if (!compact)
            {
                // Espirales de viento a los lados de la nube
                DrawOutlinedCurve(g, new[] { new PointF(cx - 42, t + 13), new PointF(cx - 28, t + 8), new PointF(cx - 18, t + 13) }, th.GlowAccent, 1.7f);
                DrawOutlinedCurve(g, new[] { new PointF(cx + 42, t + 13), new PointF(cx + 28, t + 8), new PointF(cx + 18, t + 13) }, th.GlowAccent, 1.7f);

                DrawCelestialCloud(g, cx, t + 14, 1.15f, th);

                // Destello dorado sobre la nube
                DrawDiamondGem(g, cx, t + 12, 3.6f, th.PrimaryMetal, DarkBacking);
            }
        }

        private static void DrawCelestialCloud(Graphics g, float cx, float cy, float s, RaceThemeSpec th)
        {
            Color cloudTop = Color.FromArgb(236, 248, 255);
            Color cloudLower = Color.FromArgb(172, 224, 246);

            using (var dark = new SolidBrush(DarkBacking))
            using (var topBr = new SolidBrush(cloudTop))
            using (var lowBr = new SolidBrush(cloudLower))
            using (var goldPen = new Pen(th.PrimaryMetal, 1.3f))
            {
                // Contorno oscuro detrás de la nube
                g.FillEllipse(dark, cx - 19 * s, cy - 3 * s, 16 * s, 12 * s);
                g.FillEllipse(dark, cx + 3 * s, cy - 3 * s, 16 * s, 12 * s);
                g.FillEllipse(dark, cx - 12 * s, cy - 10 * s, 24 * s, 17 * s);
                g.FillRectangle(dark, cx - 13 * s, cy + 1 * s, 26 * s, 8.5f * s);

                // Cuerpo inferior azul-cielo suave
                g.FillEllipse(lowBr, cx - 17 * s, cy - 1.5f * s, 13.5f * s, 9.5f * s);
                g.FillEllipse(lowBr, cx + 3.5f * s, cy - 1.5f * s, 13.5f * s, 9.5f * s);
                g.FillRectangle(lowBr, cx - 11.5f * s, cy + 2 * s, 23 * s, 6 * s);

                // Copos superiores blancos luminosos
                g.FillEllipse(topBr, cx - 15.5f * s, cy - 2.5f * s, 12 * s, 8.5f * s);
                g.FillEllipse(topBr, cx + 3.5f * s, cy - 2.5f * s, 12 * s, 8.5f * s);
                g.FillEllipse(topBr, cx - 10 * s, cy - 8.2f * s, 20 * s, 14 * s);

                // Filete dorado en la base de la nube
                g.DrawLine(goldPen, cx - 13 * s, cy + 7.5f * s, cx + 13 * s, cy + 7.5f * s);
            }
        }

        // =========================================================================
        // 5. TROLL: Máscara vudú con plumas + frascos mojo brillantes + colmillos
        // =========================================================================
        private static void DrawTrollMask(Graphics g, int l, int t, int r, int b, int cx, RaceThemeSpec th, bool compact)
        {
            DrawFramedEdge(g, l, t, r, b, th.PrimaryMetal, th.SecondaryAccent, 2.1f);

            // Frascos/pociones vudú mojo brillantes en esquinas superiores
            DrawVoodooPotion(g, l + 13, t + 14, th);
            DrawVoodooPotion(g, r - 13, t + 14, th);

            // Esquinas escalonadas Zandalari abajo
            DrawSteppedCorner(g, l, b, 1, -1, th.PrimaryMetal, th.GlowAccent);
            DrawSteppedCorner(g, r, b, -1, -1, th.PrimaryMetal, th.GlowAccent);

            // Emblema superior central: MÁSCARA VUDÚ CON PLUMAS TRIBALES Y COLMILLOS
            if (!compact)
            {
                DrawVoodooMaskCrest(g, cx, t + 14, th);
            }
        }

        private static void DrawVoodooPotion(Graphics g, float cx, float cy, RaceThemeSpec th)
        {
            Color cork = Color.FromArgb(182, 126, 68);
            Color glassRim = Color.FromArgb(220, 245, 240);

            using (var dark = new SolidBrush(DarkBacking))
            using (var potion = new SolidBrush(th.GlowAccent))
            using (var deep = new SolidBrush(th.SecondaryAccent))
            using (var corkBr = new SolidBrush(cork))
            using (var rim = new Pen(glassRim, 1.3f))
            {
                // Contorno oscuro del frasco
                g.FillRectangle(dark, cx - 4.2f, cy - 11.5f, 8.4f, 6.5f);
                g.FillEllipse(dark, cx - 8.5f, cy - 6.5f, 17f, 16.5f);

                // Corcho y cuello
                g.FillRectangle(corkBr, cx - 2.6f, cy - 10.2f, 5.2f, 3.6f);
                g.FillRectangle(deep, cx - 3f, cy - 6.8f, 6f, 3.2f);

                // Frasco redondo con brebaje mojo turquesa brillante
                g.FillEllipse(deep, cx - 6.8f, cy - 4.8f, 13.6f, 13.2f);
                g.FillPie(potion, cx - 6.2f, cy - 4.2f, 12.4f, 12.0f, 0, 180);
                g.DrawEllipse(rim, cx - 6.8f, cy - 4.8f, 13.6f, 13.2f);

                // Burbujas brillantes del vudú
                g.FillEllipse(Brushes.White, cx - 3.2f, cy - 1.6f, 2.2f, 2.2f);
                g.FillEllipse(potion, cx + 1.2f, cy - 2.4f, 2.0f, 2.0f);
            }
        }

        private static void DrawVoodooMaskCrest(Graphics g, float cx, float cy, RaceThemeSpec th)
        {
            // Plumas tribales de colores saliendo detrás de la máscara
            DrawFeather(g, cx - 10, cy - 4, cx - 24, cy - 12, Color.FromArgb(236, 78, 72));
            DrawFeather(g, cx + 10, cy - 4, cx + 24, cy - 12, Color.FromArgb(236, 78, 72));
            DrawFeather(g, cx - 5, cy - 7, cx - 13, cy - 14, th.GlowAccent);
            DrawFeather(g, cx + 5, cy - 7, cx + 13, cy - 14, th.GlowAccent);

            // Placa de máscara tiki tallada
            PointF[] mask = new[]
            {
                new PointF(cx - 12, cy - 8),
                new PointF(cx + 12, cy - 8),
                new PointF(cx + 10, cy + 7),
                new PointF(cx, cy + 12),
                new PointF(cx - 10, cy + 7)
            };
            DrawFilledPolygonOutlined(g, mask, Color.FromArgb(110, 64, 38), th.PrimaryMetal, 1.7f);

            // Pintura facial vudú turquesa
            using (var pen = new Pen(th.SecondaryAccent, 1.8f))
            {
                g.DrawLine(pen, cx - 9, cy - 4, cx + 9, cy - 4);
                g.DrawLine(pen, cx, cy - 6, cx, cy + 8);
            }

            // Colmillos curvos marfil saliendo de la mandíbula
            DrawOutlinedCurve(g, new[] { new PointF(cx - 8, cy + 6), new PointF(cx - 18, cy + 4), new PointF(cx - 22, cy - 2) }, Color.FromArgb(250, 242, 218), 2.5f);
            DrawOutlinedCurve(g, new[] { new PointF(cx + 8, cy + 6), new PointF(cx + 18, cy + 4), new PointF(cx + 22, cy - 2) }, Color.FromArgb(250, 242, 218), 2.5f);

            // Ojos vudú brillantes
            DrawRivet(g, cx - 4.5f, cy - 1.5f, 2.2f, th.GlowAccent);
            DrawRivet(g, cx + 4.5f, cy - 1.5f, 2.2f, th.GlowAccent);
        }

        private static void DrawFeather(Graphics g, float x1, float y1, float x2, float y2, Color color)
        {
            DrawOutlinedLine(g, x1, y1, x2, y2, color, 3.2f);
        }

        // --- Utilidades de dibujo vectorial con contorno oscuro limpio ---
        private static void DrawFramedEdge(Graphics g, int l, int t, int r, int b, Color mainColor, Color innerAccent, float width)
        {
            using (var darkPen = new Pen(DarkBacking, width + 2.4f))
            using (var mainPen = new Pen(mainColor, width))
            using (var accentPen = new Pen(innerAccent, 1f))
            {
                g.DrawRectangle(darkPen, l, t, r - l, b - t);
                g.DrawRectangle(mainPen, l, t, r - l, b - t);
                g.DrawRectangle(accentPen, l + 2, t + 2, Math.Max(10, r - l - 4), Math.Max(10, b - t - 4));
            }
        }

        private static void DrawOutlinedLine(Graphics g, float x1, float y1, float x2, float y2, Color color, float width)
        {
            using (var dark = new Pen(DarkBacking, width + 2.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (var fg = new Pen(color, width) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawLine(dark, x1, y1, x2, y2);
                g.DrawLine(fg, x1, y1, x2, y2);
            }
        }

        private static void DrawOutlinedCurve(Graphics g, PointF[] pts, Color color, float width)
        {
            using (var dark = new Pen(DarkBacking, width + 2.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            using (var fg = new Pen(color, width) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            {
                g.DrawCurve(dark, pts, 0.55f);
                g.DrawCurve(fg, pts, 0.55f);
            }
        }

        private static void DrawCornerBracket(Graphics g, int x, int y, int dx, int dy, int len, Color color, float width)
        {
            PointF[] pts = new[]
            {
                new PointF(x + dx * len, y),
                new PointF(x, y),
                new PointF(x, y + dy * len)
            };
            using (var dark = new Pen(DarkBacking, width + 2.4f) { LineJoin = LineJoin.Miter })
            using (var fg = new Pen(color, width) { LineJoin = LineJoin.Miter })
            {
                g.DrawLines(dark, pts);
                g.DrawLines(fg, pts);
            }
        }

        private static void DrawDiamondGem(Graphics g, float cx, float cy, float radius, Color fill, Color rim)
        {
            PointF[] pts = new[]
            {
                new PointF(cx, cy - radius),
                new PointF(cx + radius, cy),
                new PointF(cx, cy + radius),
                new PointF(cx - radius, cy)
            };
            DrawFilledPolygonOutlined(g, pts, fill, rim, 1.3f);
        }

        private static void DrawRivet(Graphics g, float cx, float cy, float r, Color fill)
        {
            using (var dark = new SolidBrush(DarkBacking))
            using (var fg = new SolidBrush(fill))
            {
                g.FillEllipse(dark, cx - r - 1.2f, cy - r - 1.2f, (r + 1.2f) * 2, (r + 1.2f) * 2);
                g.FillEllipse(fg, cx - r, cy - r, r * 2, r * 2);
            }
        }

        private static void DrawSpike(Graphics g, float x1, float y1, float x2, float y2, float x3, float y3, Color fill, Color rim)
        {
            PointF[] pts = new[] { new PointF(x1, y1), new PointF(x2, y2), new PointF(x3, y3) };
            DrawFilledPolygonOutlined(g, pts, fill, rim, 1.6f);
        }

        private static void DrawGothicCorner(Graphics g, int x, int y, int dx, int dy, Color metal, Color glow)
        {
            PointF[] pts = new[]
            {
                new PointF(x + dx * 26, y),
                new PointF(x + dx * 12, y + dy * 4),
                new PointF(x, y),
                new PointF(x + dx * 4, y + dy * 12),
                new PointF(x, y + dy * 26)
            };
            using (var dark = new Pen(DarkBacking, 4.2f) { LineJoin = LineJoin.Bevel })
            using (var fg = new Pen(metal, 2.0f) { LineJoin = LineJoin.Bevel })
            {
                g.DrawLines(dark, pts);
                g.DrawLines(fg, pts);
            }
            DrawDiamondGem(g, x + dx * 8, y + dy * 8, 3.6f, glow, metal);
        }

        private static void DrawSteppedCorner(Graphics g, int x, int y, int dx, int dy, Color gold, Color jade)
        {
            PointF[] pts = new[]
            {
                new PointF(x + dx * 24, y),
                new PointF(x + dx * 13, y),
                new PointF(x + dx * 13, y + dy * 6),
                new PointF(x + dx * 6, y + dy * 6),
                new PointF(x + dx * 6, y + dy * 13),
                new PointF(x, y + dy * 13),
                new PointF(x, y + dy * 24)
            };
            using (var dark = new Pen(DarkBacking, 4.2f) { LineJoin = LineJoin.Miter })
            using (var fg = new Pen(gold, 2.0f) { LineJoin = LineJoin.Miter })
            {
                g.DrawLines(dark, pts);
                g.DrawLines(fg, pts);
            }
            DrawDiamondGem(g, x + dx * 10, y + dy * 10, 3.4f, jade, gold);
        }

        private static void DrawFilledPolygonOutlined(Graphics g, PointF[] pts, Color fill, Color rim, float rimWidth)
        {
            using (var darkPen = new Pen(DarkBacking, rimWidth + 2.2f) { LineJoin = LineJoin.Round })
            using (var fillBrush = new SolidBrush(fill))
            using (var rimPen = new Pen(rim, rimWidth) { LineJoin = LineJoin.Round })
            {
                g.DrawPolygon(darkPen, pts);
                g.FillPolygon(fillBrush, pts);
                g.DrawPolygon(rimPen, pts);
            }
        }
    }
}
