using System;
using UnityEngine;

namespace MaviKirmizi
{
    /// <summary>
    /// How a match looks and what it calls things. Holds no balance numbers: those are in GameRules and equal for every theme.
    /// Empty pictures fall back to the placeholder shapes.
    /// </summary>
    [CreateAssetMenu(menuName = "Mavi Kirmizi/Theme")]
    public sealed class Theme : ScriptableObject
    {
        /// <summary>In radii of the unit. Feet is how far below its middle a unit stands.</summary>
        public const float PictureHeight = 3.5f, PictureWidth = 4.2f, Feet = 0.95f;

        [Serializable]
        public sealed class UnitLook
        {
            public string name;
            [Tooltip("Scaled to the size of the unit, feet at the bottom edge. Empty: placeholder shape.")]
            public Sprite picture;
        }

        [Serializable]
        public sealed class SideLook
        {
            public string name;
            public Color color = Color.white;
            [Tooltip("Words viewers write in the chat. The first one is shown on screen; case and Turkish letters do not matter.")]
            public string[] words = new string[0];
            public UnitLook soldier = new UnitLook(), archer = new UnitLook(), knight = new UnitLook(), giant = new UnitLook();
            [Tooltip("The free guards. They must not pass for a viewer's unit.")]
            public Sprite guard;
            [Tooltip("Stretched over the castle, 960x155 stage pixels. Empty: placeholder castle.")]
            public Sprite castle;

            public Sprite Picture(UnitKind kind)
            {
                switch (kind)
                {
                    case UnitKind.Soldier: return soldier.picture;
                    case UnitKind.Archer: return archer.picture;
                    case UnitKind.Knight: return knight.picture;
                    case UnitKind.Giant: return giant.picture;
                    default: return guard;
                }
            }

            /// <summary>World units per unit of radius: all pictures get the same height, very wide ones are held back.</summary>
            public static float Scale(Sprite picture) =>
                Mathf.Min(PictureHeight / picture.rect.height, PictureWidth / picture.rect.width) * picture.pixelsPerUnit / Stage.PixelsPerUnit;

            /// <summary>Distance from the middle of a unit up to the top of its picture, in stage pixels.</summary>
            public float TopOf(UnitKind kind, float radius)
            {
                Sprite picture = Picture(kind);
                if (picture == null) return radius * (kind == UnitKind.Giant ? 1.4f : 1f);
                return radius * (Mathf.Min(PictureHeight, PictureWidth * picture.rect.height / picture.rect.width) - Feet);
            }

            internal Side ToSide() => new Side(name, words, new[] { soldier.name, archer.name, knight.name, giant.name });
        }

        public string title;
        public SideLook bottom = new SideLook();
        public SideLook top = new SideLook();
        [Tooltip("Stretched over the whole 1080x1920 stage. Empty: green field.")]
        public Sprite background;
        [Tooltip("Always on screen while this theme runs, for example a legal notice. Empty: nothing.")]
        public string notice;
        /// <summary>Where a tournament stands; only the themes a cup makes have it.</summary>
        [System.NonSerialized] public string cupLine;

        public SideLook Look(Team team) => team == Team.Blue ? bottom : top;
        public Sides ToSides() => new Sides(bottom.ToSide(), top.ToSide());
    }
}
