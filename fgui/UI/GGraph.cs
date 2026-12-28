using System;
using System.Collections.Generic;
using Godot;
using FairyGUI.Utils;

namespace FairyGUI
{
    /// <summary>
    /// GGraph class.
    /// 对应编辑器里的图形对象。图形有两个用途，一是用来显示简单的图形，例如矩形等；二是作为一个占位的用途，
    /// 可以将本对象替换为其他对象，或者在它的前后添加其他对象，相当于一个位置和深度的占位；还可以直接将内容设置
    /// 为原生对象。
    /// </summary>
    public enum GGraphType
    {
        Empty = 0,
        Rect = 1,
        Ellipse = 2,
        Polygon = 3,
        RegularPolygon = 4,
    }

    public class GGraph : GObject, IColorGear
    {
        NShape _shape;

        GGraphType _type;
        float _lineSize = 1;
        Color _lineColor = Colors.Black;
        Color _fillColor = Colors.White;
        float _corner;
        float[] _cornerRadius;
        int _sides;
        float _startAngle;
        float[] _polygonPoints;
        float[] _distances;

        public GGraph()
        {
        }

        override protected void CreateDisplayObject()
        {
            _shape = new NShape(this);
            displayObject = _shape;
        }

        /// <summary>
        /// Replace this object to another object in the display list.
        /// 在显示列表中，将指定对象取代这个图形对象。这个图形对象相当于一个占位的用途。
        /// </summary>
        /// <param name="target">Target object.</param>
        public void ReplaceMe(GObject target)
        {
            if (parent == null)
                throw new Exception("parent not set");

            target.name = this.name;
            target.alpha = this.alpha;
            target.rotation = this.rotation;
            target.visible = this.visible;
            target.touchable = this.touchable;
            target.grayed = this.grayed;
            target.SetXY(this.x, this.y);
            target.SetSize(this.width, this.height);

            int index = parent.GetChildIndex(this);
            parent.AddChildAt(target, index);
            target.relations.CopyFrom(this.relations);

            parent.RemoveChild(this, true);
        }

        /// <summary>
        /// Add another object before this object.
        /// 在显示列表中，将另一个对象插入到这个对象的前面。
        /// </summary>
        /// <param name="target">Target object.</param>
        public void AddBeforeMe(GObject target)
        {
            if (parent == null)
                throw new Exception("parent not set");

            int index = parent.GetChildIndex(this);
            parent.AddChildAt(target, index);
        }

        /// <summary>
        /// Add another object after this object.
        /// 在显示列表中，将另一个对象插入到这个对象的后面。
        /// </summary>
        /// <param name="target">Target object.</param>
        public void AddAfterMe(GObject target)
        {
            if (parent == null)
                throw new Exception("parent not set");

            int index = parent.GetChildIndex(this);
            index++;
            parent.AddChildAt(target, index);
        }

        public Color color
        {
            get { return _fillColor; }
            set
            {
                if (_fillColor != value)
                {
                    _fillColor = value;
                    UpdateGear(4);
                    if (_type != GGraphType.Empty)
                        UpdateGraph();
                    else if (_shape != null)
                        _shape.fillColor = value; // 保持旧行为：空图形也同步底层颜色
                }
            }
        }

        public Color fillColor
        {
            get { return color; }
            set { color = value; }
        }
        public Color lineColor
        {
            get { return _lineColor; }
            set
            {
                if (_lineColor != value)
                {
                    _lineColor = value;
                    if (_type != GGraphType.Empty)
                        UpdateGraph();
                    else if (_shape != null)
                        _shape.lineColor = value; // 保持旧行为：空图形也同步底层颜色
                }
            }
        }

        /// <summary>
        /// 图形类型。
        /// </summary>
        public GGraphType type
        {
            get { return _type; }
            set
            {
                if (_type != value)
                {
                    _type = value;
                    UpdateGraph();
                }
            }
        }

        /// <summary>
        /// 线宽。
        /// </summary>
        public float lineSize
        {
            get { return _lineSize; }
            set
            {
                if (_lineSize != value)
                {
                    _lineSize = value;
                    UpdateGraph();
                }
            }
        }

        /// <summary>
        /// 圆角半径（矩形）。
        /// </summary>
        public float corner
        {
            get { return _corner; }
            set
            {
                if (_corner != value)
                {
                    _corner = value;
                    if (_type == GGraphType.Rect)
                    {
                        if (_corner > 0)
                            _cornerRadius = new float[] { value, value, value, value };
                        else
                            _cornerRadius = null;
                        UpdateGraph();
                    }
                }
            }
        }

        /// <summary>
        /// 四角圆角半径（矩形）。
        /// </summary>
        public float[] cornerRadius
        {
            get { return _cornerRadius; }
            set
            {
                _cornerRadius = value;
                if (_type == GGraphType.Rect)
                    UpdateGraph();
            }
        }

        /// <summary>
        /// 多边形顶点（扁平数组，x0,y0,x1,y1,...）。
        /// </summary>
        public float[] polygonPoints
        {
            get { return _polygonPoints; }
            set
            {
                _polygonPoints = value;
                if (_type == GGraphType.Polygon)
                    UpdateGraph();
            }
        }

        /// <summary>
        /// 正多边形边数。
        /// </summary>
        public int sides
        {
            get { return _sides; }
            set
            {
                if (_sides != value)
                {
                    _sides = value;
                    if (_type == GGraphType.RegularPolygon)
                        UpdateGraph();
                }
            }
        }

        /// <summary>
        /// 正多边形起始角度。
        /// </summary>
        public float startAngle
        {
            get { return _startAngle; }
            set
            {
                if (_startAngle != value)
                {
                    _startAngle = value;
                    if (_type == GGraphType.RegularPolygon)
                        UpdateGraph();
                }
            }
        }

        /// <summary>
        /// 正多边形各顶点距离比例。
        /// </summary>
        public float[] distances
        {
            get { return _distances; }
            set
            {
                _distances = value;
                if (_type == GGraphType.RegularPolygon)
                    UpdateGraph();
            }
        }

        /// <summary>
        /// 按当前属性重新绘制图形。
        /// </summary>
        public void UpdateGraph()
        {
            _shape.Clear();

            float w = this.width;
            float h = this.height;
            if (w == 0 || h == 0)
                return;

            switch (_type)
            {
                case GGraphType.Rect:
                    if (_cornerRadius != null)
                        _shape.DrawRoundRect(_lineSize, _lineColor, _fillColor,
                            _cornerRadius[0], _cornerRadius[1], _cornerRadius[2], _cornerRadius[3]);
                    else
                        _shape.DrawRect(_lineSize, _lineColor, _fillColor);
                    break;
                case GGraphType.Ellipse:
                    _shape.DrawEllipse(_lineSize, _fillColor, _lineColor, _fillColor, 0, 360);
                    break;
                case GGraphType.Polygon:
                    {
                        List<Vector2> pts = new List<Vector2>();
                        if (_polygonPoints != null)
                        {
                            for (int i = 0; i + 1 < _polygonPoints.Length; i += 2)
                                pts.Add(new Vector2(_polygonPoints[i], _polygonPoints[i + 1]));
                        }
                        _shape.DrawPolygon(pts, _fillColor, _lineSize, _lineColor);
                    }
                    break;
                case GGraphType.RegularPolygon:
                    _shape.DrawRegularPolygon(_sides, _lineSize, _fillColor, _lineColor, _fillColor, _startAngle, _distances);
                    break;
            }
        }

        /// <summary>
        /// Get the shape object. It can be used for drawing.
        /// 获取图形的原生对象，可用于绘制图形。
        /// </summary>
        public NShape shape
        {
            get { return _shape; }
        }

        /// <summary>
        /// Draw a rectangle.
        /// 画矩形。
        /// </summary>
        /// <param name="aWidth">Width</param>
        /// <param name="aHeight">Height</param>
        /// <param name="lineSize">Line size</param>
        /// <param name="lineColor">Line color</param>
        /// <param name="fillColor">Fill color</param>
        public void DrawRect(float aWidth, float aHeight, int lineSize, Color lineColor, Color fillColor)
        {
            _type = GGraphType.Rect;
            _lineSize = lineSize;
            _lineColor = lineColor;
            _fillColor = fillColor;
            _cornerRadius = null;
            this.SetSize(aWidth, aHeight);
            UpdateGraph();
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="aWidth"></param>
        /// <param name="aHeight"></param>
        /// <param name="fillColor"></param>
        /// <param name="corner"></param>
        public void DrawRoundRect(float aWidth, float aHeight, Color fillColor, float[] corner)
        {
            _type = GGraphType.Rect;
            _fillColor = fillColor;
            _lineSize = 0; // 与原实现一致：无描边
            _cornerRadius = corner;
            this.SetSize(aWidth, aHeight);
            UpdateGraph();
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="aWidth"></param>
        /// <param name="aHeight"></param>
        /// <param name="fillColor"></param>
        public void DrawEllipse(float aWidth, float aHeight, Color fillColor)
        {
            _type = GGraphType.Ellipse;
            _fillColor = fillColor;
            _lineSize = 0; // 与原实现一致：无描边
            this.SetSize(aWidth, aHeight);
            UpdateGraph();
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="aWidth"></param>
        /// <param name="aHeight"></param>
        /// <param name="points"></param>
        /// <param name="fillColor"></param>
        void SetPolygonPoints(IList<Vector2> points)
        {
            _polygonPoints = new float[points.Count * 2];
            for (int i = 0; i < points.Count; i++)
            {
                _polygonPoints[i * 2] = points[i].X;
                _polygonPoints[i * 2 + 1] = points[i].Y;
            }
        }

        public void DrawPolygon(float aWidth, float aHeight, IList<Vector2> points, Color fillColor)
        {
            _type = GGraphType.Polygon;
            _fillColor = fillColor;
            _lineSize = 0;
            SetPolygonPoints(points);
            this.SetSize(aWidth, aHeight);
            UpdateGraph();
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="aWidth"></param>
        /// <param name="aHeight"></param>
        /// <param name="points"></param>
        /// <param name="fillColor"></param>
        /// <param name="lineSize"></param>
        /// <param name="lineColor"></param>
        public void DrawPolygon(float aWidth, float aHeight, IList<Vector2> points, Color fillColor, float lineSize, Color lineColor)
        {
            _type = GGraphType.Polygon;
            _fillColor = fillColor;
            _lineSize = lineSize;
            _lineColor = lineColor;
            SetPolygonPoints(points);
            this.SetSize(aWidth, aHeight);
            UpdateGraph();
        }

        /// <summary>
        /// 画正多边形（对应 Laya 版 GGraph.drawRegularPolygon）。
        /// </summary>
        public void DrawRegularPolygon(float aWidth, float aHeight, float lineSize, Color lineColor, Color fillColor,
            int sides, float startAngle = 0, float[] distances = null)
        {
            _type = GGraphType.RegularPolygon;
            _lineSize = lineSize;
            _lineColor = lineColor;
            _fillColor = fillColor;
            _sides = sides;
            _startAngle = startAngle;
            _distances = distances;
            this.SetSize(aWidth, aHeight);
            UpdateGraph();
        }

        /// <summary>
        /// 尺寸变化时重绘图形。
        /// </summary>
        override protected void HandleSizeChanged(bool fromNode)
        {
            base.HandleSizeChanged(fromNode);
            if (_type != GGraphType.Empty)
                UpdateGraph();
        }
        public override GObject HitTest(Vector2 viewPoint, bool forceTest = false)
        {
            if (displayObject == null)
                return null;
            if (!forceTest && (!touchable || !visible || !internalVisible))
                return null;
            var localPoint = ViewportToLocal(viewPoint);
            if (!_shape.HitTest(new Rect(0, 0, _width, _height), localPoint))
                return null;
            return this;
        }

        public override object GetProp(int index)
        {
            if ((ObjectPropID)index == ObjectPropID.Color)
                return this.color;
            else
                return base.GetProp(index);
        }

        public override void SetProp(int index, object value)
        {
            if ((ObjectPropID)index == ObjectPropID.Color)
                this.color = (Color)value;
            else
                base.SetProp(index, value);
        }

        override public void Setup_BeforeAdd(ByteBuffer buffer, int beginPos)
        {
            base.Setup_BeforeAdd(buffer, beginPos);

            buffer.Seek(beginPos, 5);

            int type = buffer.ReadByte();
            _type = (GGraphType)type;
            if (type != 0)
            {
                _lineSize = buffer.ReadInt();
                _lineColor = buffer.ReadColor();
                _fillColor = buffer.ReadColor();
                bool roundedRect = buffer.ReadBool();
                _cornerRadius = null;
                if (roundedRect)
                {
                    _cornerRadius = new float[4];
                    for (int i = 0; i < 4; i++)
                        _cornerRadius[i] = buffer.ReadFloat();
                }

                if (type == 3)
                {
                    int cnt = buffer.ReadShort() / 2;
                    _polygonPoints = new float[cnt * 2];
                    for (int i = 0; i < cnt; i++)
                    {
                        _polygonPoints[i * 2] = buffer.ReadFloat();
                        _polygonPoints[i * 2 + 1] = buffer.ReadFloat();
                    }
                }
                else if (type == 4)
                {
                    _sides = buffer.ReadShort();
                    _startAngle = buffer.ReadFloat();
                    int cnt = buffer.ReadShort();
                    _distances = null;
                    if (cnt > 0)
                    {
                        _distances = new float[cnt];
                        for (int i = 0; i < cnt; i++)
                            _distances[i] = buffer.ReadFloat();
                    }
                }

                UpdateGraph();
            }
        }
    }
}
