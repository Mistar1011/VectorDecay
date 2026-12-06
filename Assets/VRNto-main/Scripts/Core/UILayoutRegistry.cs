using System.Collections.Generic;
using UnityEngine;

namespace NTO.Radiation
{
    public static class UILayoutRegistry
    {
        static readonly List<Rect> rects = new List<Rect>();
        static int lastFrame = -1;

        public static void Register(Rect r)
        {
            if (Time.frameCount != lastFrame)
            {
                rects.Clear();
                lastFrame = Time.frameCount;
            }
            rects.Add(r);
        }

        public static bool IsOverUI(Vector2 mousePosition)
        {
            Vector2 gui = new Vector2(mousePosition.x, Screen.height - mousePosition.y);
            for (int i = 0; i < rects.Count; i++)
                if (rects[i].Contains(gui)) return true;
            return false;
        }
    }
}
