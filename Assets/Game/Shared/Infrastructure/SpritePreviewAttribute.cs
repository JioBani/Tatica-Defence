using UnityEngine;

namespace Tatica.Shared.Infrastructure
{
    public class SpritePreviewAttribute : PropertyAttribute
    {
        public int Height;
        public SpritePreviewAttribute(int height = 140) { Height = height; }
    }
}
