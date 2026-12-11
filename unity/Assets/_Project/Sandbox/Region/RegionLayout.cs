using System;
using System.Collections.Generic;
using UnityEngine;

namespace DaoTriThuc.Sandbox.Region
{
    public sealed class RegionLayout : ScriptableObject
    {
        public enum IslandShape { A, B, C, D }

        [Serializable]
        public struct Slot
        {
            [SerializeField] private Vector2 position;
            [SerializeField] private float yaw;
            [SerializeField] private IslandShape shape;
            [SerializeField] private float scale;
            [SerializeField] private int previewTier;

            public Vector2 Position => position;
            public float Yaw => yaw;
            public IslandShape Shape => shape;
            public float Scale => scale;
            public int PreviewTier => previewTier;

            public Slot(float x, float z, float yaw, IslandShape shape, float scale, int previewTier)
            {
                position = new Vector2(x, z);
                this.yaw = yaw;
                this.shape = shape;
                this.scale = scale;
                this.previewTier = previewTier;
            }
        }

        [SerializeField] private Slot[] slots = Array.Empty<Slot>();
        public IReadOnlyList<Slot> Slots => slots;

        public void SetSlots(Slot[] value) => slots = (Slot[])value.Clone();
    }
}
