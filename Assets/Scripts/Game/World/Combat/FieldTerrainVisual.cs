using Game.DataLoader;
using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using UnityEngine;

namespace Game.World
{
    public class FieldTerrainVisual : MonoBehaviour
    {
        private const int SortingTerrain = -80;

        private const int SortingMeteorAura = -82;

        private const int SortingMeteorFlame = -81;

        private const int SortingMeteorHit = -79;


        private const float MeteorWobble = 0.05f;

        private const float MeteorWobbleRate = 1.6f;

        private const int MeteorTrailSteps = 22;

        private const float MeteorTrailSway = 0.35f;

        private const float MeteorTrailSwayRate = 5f;

        private const float MeteorTrailSwayWave = 5f;

        private const float MeteorHoodScale = 1.25f;

        private const float MeteorHoodAhead = 0.15f;

        private const float MeteorCoreReach = 0.45f;

        private const string TerrainDirectory = "terrain";

        private const string MeteorSpriteName = "dark_rock_fragment_128";

        private const float RockDrawScale = 2.14f;

        private List<ShapeVisual> _shapeList = new List<ShapeVisual>(64);

        private int _cursor;

        private int _created;

        public void Render(CombatContext context, float time, CombatGlowStyleData glow)
        {
            _cursor = 0;

            var field = context != null ? context.Field : null;
            if (field != null && field.On && CombatPrefabs.Shape != null)
            {
                DrawTerrain(field, time, context.Time, glow);
            }

            for(int i = _cursor; i < _shapeList.Count; ++i)
            {
                if (_shapeList[i].gameObject.activeSelf)
                {
                    _shapeList[i].gameObject.SetActive(false);
                }
            }
        }

        public void ReleaseAll()
        {
            for(int i = 0; i < _shapeList.Count; ++i)
            {
                _shapeList[i].gameObject.SetActive(false);
            }
            _cursor = 0;
        }

        private void DrawTerrain(CombatFieldState field, float time, float combatTime, CombatGlowStyleData glow)
        {
            var list = field.TerrainNearList;
            for(int i = 0; i < list.Count; ++i)
            {
                var rock = list[i];
                if (rock.Dead)
                {
                    continue;
                }

                var meteor = rock.Falling ? MeteorSprite() : null;
                if (rock.Falling)
                {
                    DrawMeteorAura(rock, meteor, glow);
                    DrawMeteorFlame(rock, meteor, glow, time);
                    DrawMeteorEmbers(rock, meteor, glow, time);
                }

                if (rock.RotSpeed != 0f)
                {
                    rock.Rot += rock.RotSpeed;
                }
                if (rock.Falling)
                {
                    rock.Rot = Mathf.Atan2(rock.SpeedY, rock.SpeedX) - Mathf.PI * 0.5f
                        + MeteorWobble * Mathf.Sin(time * MeteorWobbleRate + rock.Seed * 3f);
                }

                var flash = rock.FlashT > 0f && combatTime < rock.FlashT ? (rock.FlashT - combatTime) / glow.MeteorHitSeconds : 0f;
                var punch = 1f + glow.MeteorHitPunch * flash;
                if (meteor != null)
                {
                    DrawMeteorBody(rock, meteor, Color.white, SortingTerrain, false, punch);
                }

                if (meteor != null && flash > 0f)
                {
                    DrawMeteorBody(rock, meteor, Alpha(Color.white, glow.MeteorHitFlashAlpha * flash), SortingMeteorHit, true, punch);
                }
            }
        }

        private void DrawMeteorBody(FieldRock rock, Sprite sprite, Color color, int order, bool additive, float scale)
        {
            MeteorGeom(rock, sprite, out var halfW, out var halfH);
            var node = additive ? NextAdditive(order) : Next(order);
            node.DrawImage(sprite, rock.ImageX, rock.ImageY, halfW * scale, halfH * scale,
                CombatWorldSpace.ToRotationZ(rock.Rot + Mathf.PI * 0.5f), color);
        }

        private void DrawMeteorAura(FieldRock rock, Sprite sprite, CombatGlowStyleData glow)
        {
            MeteorGeom(rock, sprite, out var halfW, out var halfH);
            var radius = Mathf.Max(halfW, halfH) * glow.MeteorGlowSpan;
            Next(SortingMeteorAura).DrawImage(glow.EnemyGlow(EnemyShotShapeType.Ball), rock.ImageX, rock.ImageY,
                radius, radius, 0f, glow.MeteorGlowColor);
        }

        private void DrawMeteorFlame(FieldRock rock, Sprite meteor, CombatGlowStyleData glow, float time)
        {
            var speed = Mathf.Sqrt(rock.SpeedX * rock.SpeedX + rock.SpeedY * rock.SpeedY);
            var puff = glow.GlowCircle;
            if (puff == null || speed <= 0f)
            {
                return;
            }
            MeteorGeom(rock, meteor, out var halfW, out var halfH);
            var radius = Mathf.Max(halfW, halfH);
            var backX = -rock.SpeedX / speed;
            var backY = -rock.SpeedY / speed;
            var sideX = -backY;
            var sideY = backX;
            var length = radius * glow.MeteorFlameLength * 2.4f;
            var flicker = 1f + glow.MeteorFlickerAmount * Mathf.Sin(time * glow.MeteorFlickerRate + rock.Seed * 5f);

            var hood = radius * MeteorHoodScale;
            DrawFlamePuff(puff, rock.ImageX - backX * radius * MeteorHoodAhead, rock.ImageY - backY * radius * MeteorHoodAhead,
                hood, glow.MeteorFlameColor, 0.9f);

            for(int i = 0; i < MeteorTrailSteps; ++i)
            {
                var t = (i + 1f) / MeteorTrailSteps;
                var sway = Mathf.Sin(time * MeteorTrailSwayRate - t * MeteorTrailSwayWave + rock.Seed * 7f)
                    * radius * MeteorTrailSway * t;
                var distance = t * length * flicker;
                var x = rock.ImageX + backX * distance + sideX * sway;
                var y = rock.ImageY + backY * distance + sideY * sway;
                var fade = 1f - t;
                var size = radius * Mathf.Lerp(MeteorHoodScale * 0.95f, 0.16f, Mathf.Pow(t, 0.8f));
                var outer = Color.Lerp(glow.MeteorFlameColor, glow.MeteorGlowColor, t);
                DrawFlamePuff(puff, x, y, size, outer, Mathf.Pow(fade, 0.9f) * 0.55f);
                if (t < MeteorCoreReach)
                {
                    var coreFade = 1f - t / MeteorCoreReach;
                    DrawFlamePuff(puff, x, y, size * glow.MeteorFlameCoreScale, glow.MeteorFlameCoreColor, coreFade * 0.8f);
                }
            }
        }

        private void DrawMeteorEmbers(FieldRock rock, Sprite meteor, CombatGlowStyleData glow, float time)
        {
            var speed = Mathf.Sqrt(rock.SpeedX * rock.SpeedX + rock.SpeedY * rock.SpeedY);
            var puff = glow.GlowCircle;
            var life = Mathf.Max(0.05f, glow.MeteorEmberLifeSeconds);
            var count = Mathf.Max(1, Mathf.CeilToInt(glow.MeteorEmberRate * life));
            if (puff == null || speed <= 0f)
            {
                return;
            }
            MeteorGeom(rock, meteor, out var halfW, out var halfH);
            var radius = Mathf.Max(halfW, halfH);
            var backX = -rock.SpeedX / speed;
            var backY = -rock.SpeedY / speed;
            var sideX = -backY;
            var sideY = backX;
            for(int i = 0; i < count; ++i)
            {
                var born = time / life + i / (float)count;
                var age = born - Mathf.Floor(born);
                var epoch = Mathf.Floor(born) * count + i;
                var lateral = (Hash(rock.Seed, epoch) * 2f - 1f) * glow.MeteorEmberSpread * radius;
                var drift = (Hash(rock.Seed + 3.7f, epoch) * 2f - 1f) * radius * 0.4f * age;
                var distance = radius * (0.3f + age * glow.MeteorFlameLength * 1.6f);
                var x = rock.ImageX + backX * distance + sideX * (lateral + drift);
                var y = rock.ImageY + backY * distance + sideY * (lateral + drift);
                var size = glow.MeteorEmberSize * (1f - age * 0.6f);
                var color = glow.MeteorEmberColor;
                color.a *= 1f - age;
                if (color.a > 0.01f)
                {
                    Next(SortingMeteorFlame).DrawImage(puff, x, y, size, size, 0f, color);
                }
            }
        }

        private static float Hash(float seed, float index)
        {
            var v = Mathf.Sin(seed * 12.9898f + index * 78.233f) * 43758.5453f;
            return v - Mathf.Floor(v);
        }

        private void DrawFlamePuff(Sprite puff, float x, float y, float radius, Color color, float strength)
        {
            color.a = Mathf.Clamp01(color.a * strength);
            if (color.a <= 0.01f)
            {
                return;
            }
            Next(SortingMeteorFlame).DrawImage(puff, x, y, radius, radius, 0f, color);
        }

        private static void MeteorGeom(FieldRock rock, Sprite sprite, out float halfW, out float halfH)
        {
            if (sprite != null && sprite.rect.width > 0f)
            {
                halfW = rock.R * RockDrawScale * 0.5f;
                halfH = halfW * (sprite.rect.height / sprite.rect.width);
                return;
            }
            halfW = rock.R * 0.95f;
            halfH = halfW;
        }

        private static Color Alpha(Color color, float alpha)
        {
            color.a = Mathf.Clamp01(alpha);
            return color;
        }

        private static Sprite MeteorSprite()
        {
            return SpriteLoaders.Instance.Background.Get(ArtPath.Combine(TerrainDirectory, MeteorSpriteName));
        }

        private ShapeVisual Next(int sortingOrder)
        {
            ShapeVisual visual;
            if (_cursor < _shapeList.Count)
            {
                visual = _shapeList[_cursor];
                if (visual.gameObject.activeSelf == false)
                {
                    visual.gameObject.SetActive(true);
                }
            }
            else
            {
                visual = Instantiate(CombatPrefabs.Shape, transform, false);
                visual.name = "FieldTerrain" + _created++;
                _shapeList.Add(visual);
            }
            _cursor++;
            visual.SetSortingOrder(sortingOrder);
            visual.SetAdditive(false);

            return visual;
        }

        private ShapeVisual NextAdditive(int sortingOrder)
        {
            var visual = Next(sortingOrder);
            visual.SetAdditive(true);
            return visual;
        }
    }
}
