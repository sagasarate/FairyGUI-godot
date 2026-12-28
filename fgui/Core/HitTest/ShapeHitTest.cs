using Godot;

namespace FairyGUI
{
    /// <summary>
    /// 
    /// </summary>
    public class ShapeHitTest : IHitTest
    {
        /// <summary>
        /// 
        /// </summary>
        public IDisplayObject shape;
        public float offsetX;
        public float offsetY;

        public ShapeHitTest(IDisplayObject obj) : this(obj, 0, 0)
        {
        }

        public ShapeHitTest(IDisplayObject obj, float offsetX, float offsetY)
        {
            shape = obj;
            this.offsetX = offsetX;
            this.offsetY = offsetY;
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="contentRect"></param>
        /// <param name="localPoint"></param>
        /// <returns></returns>
        public bool HitTest(Rect contentRect, Vector2 localPoint)
        {
            IHitTest ht = shape as IHitTest;
            if (ht == null)
                return false;

            Vector2 point = new Vector2(localPoint.X - offsetX, localPoint.Y - offsetY);
            Rect rect = Rect.zero;
            rect.width = shape.width;
            rect.height = shape.height;
            return rect.Contains(point) && ht.HitTest(rect, point);
        }
    }
}
