using FairyGUI.Utils;

namespace FairyGUI
{
    /// <summary>
    /// Gear is a connection between object and controller.
    /// </summary>
    abstract public class GearBase
    {
        public static bool disableAllTweenEffect = false;
        public static bool enableStateUpdateEvent = false;

        /// <summary>
        /// 状态写回事件负载。对应 Laya 版 GEAR_STATE_UPDATE 的参数 [gear, pageId, value]。
        /// </summary>
        public class StateUpdateEvent
        {
            public GearBase Gear;
            public string PageId;
            public object Value;

            public StateUpdateEvent(GearBase gear, string pageId, object value)
            {
                Gear = gear;
                PageId = pageId;
                Value = value;
            }
        }

        protected GObject _owner;
        protected Controller _controller;
        protected GearTweenConfig _tweenConfig;

        public GearBase(GObject owner)
        {
            _owner = owner;
        }

        /// <summary>
        /// 按索引创建对应类型的齿轮（对应 Laya 版 GearBase.create）。
        /// </summary>
        public static GearBase Create(GObject owner, int index)
        {
            switch (index)
            {
                case 0: return new GearDisplay(owner);
                case 1: return new GearXY(owner);
                case 2: return new GearSize(owner);
                case 3: return new GearLook(owner);
                case 4: return new GearColor(owner);
                case 5: return new GearAnimation(owner);
                case 6: return new GearText(owner);
                case 7: return new GearIcon(owner);
                case 8: return new GearDisplay2(owner);
                case 9: return new GearFontSize(owner);
                default: throw new System.Exception("FairyGUI: invalid gear index!");
            }
        }

        public GObject owner
        {
            get { return _owner; }
        }

        public void Dispose()
        {
            if (_tweenConfig != null && _tweenConfig._tweener != null)
            {
                _tweenConfig._tweener.Kill();
                _tweenConfig._tweener = null;
            }
        }

        /// <summary>
        /// Controller object.
        /// </summary>
        public Controller controller
        {
            get
            {
                return _controller;
            }

            set
            {
                if (value != _controller)
                {
                    _controller = value;
                    if (_controller != null)
                        Init();
                }
            }
        }

        public GearTweenConfig tweenConfig
        {
            get
            {
                if (_tweenConfig == null)
                    _tweenConfig = new GearTweenConfig();
                return _tweenConfig;
            }
        }

        public void Setup(ByteBuffer buffer)
        {
            _controller = _owner.parent.GetControllerAt(buffer.ReadShort());
            Init();

            int cnt = buffer.ReadShort();
            if (this is GearDisplay)
            {
                ((GearDisplay)this).pages = buffer.ReadSArray(cnt);
            }
            else if (this is GearDisplay2)
            {
                ((GearDisplay2)this).pages = buffer.ReadSArray(cnt);
            }
            else
            {
                for (int i = 0; i < cnt; i++)
                {
                    string page = buffer.ReadS();
                    if (page == null)
                        continue;

                    AddStatus(page, buffer);
                }

                if (buffer.ReadBool())
                    AddStatus(null, buffer);
            }

            if (buffer.ReadBool())
            {
                _tweenConfig = new GearTweenConfig();
                _tweenConfig.easeType = (EaseType)buffer.ReadByte();
                _tweenConfig.duration = buffer.ReadFloat();
                _tweenConfig.delay = buffer.ReadFloat();
            }

            if (buffer.version >= 2)
            {
                if (this is GearXY)
                {
                    if (buffer.ReadBool())
                    {
                        ((GearXY)this).positionsInPercent = true;
                        for (int i = 0; i < cnt; i++)
                        {
                            string page = buffer.ReadS();
                            if (page == null)
                                continue;

                            ((GearXY)this).AddExtStatus(page, buffer);
                        }

                        if (buffer.ReadBool())
                            ((GearXY)this).AddExtStatus(null, buffer);
                    }
                }
                else if (this is GearDisplay2)
                    ((GearDisplay2)this).condition = buffer.ReadByte();
            }

            if (buffer.version >= 4 && _tweenConfig != null && _tweenConfig.easeType == EaseType.Custom)
            {
                _tweenConfig.customEase = new CustomEase();
                _tweenConfig.customEase.Create(buffer.ReadPath());
            }

            if (buffer.version >= 6)
            {
                if (this is GearAnimation)
                {
                    for (int i = 0; i < cnt; i++)
                    {
                        string page = buffer.ReadS();
                        if (page == null)
                            continue;

                        ((GearAnimation)this).AddExtStatus(page, buffer);
                    }

                    if (buffer.ReadBool())
                        ((GearAnimation)this).AddExtStatus(null, buffer);
                }
            }
        }

        virtual public void UpdateFromRelations(float dx, float dy)
        {
        }

        /// <summary>
        /// 属性变化写回齿轮后派发状态事件（编辑器用于同步 XML 模型）。
        /// </summary>
        protected void FireStateUpdate(object value)
        {
            if (enableStateUpdateEvent)
                _owner.DispatchEvent("onGearStateUpdate", new StateUpdateEvent(this, _controller.selectedPageId, value));
        }

        abstract protected void AddStatus(string pageId, ByteBuffer buffer);
        abstract protected void Init();

        /// <summary>
        /// Call when controller active page changed.
        /// </summary>
        abstract public void Apply();

        /// <summary>
        /// Call when object's properties changed.
        /// </summary>
        abstract public void UpdateState();
    }

    public class GearTweenConfig
    {
        /// <summary>
        /// Use tween to apply change.
        /// </summary>
        public bool tween;

        /// <summary>
        /// Ease type.
        /// </summary>
        public EaseType easeType;

        /// <summary>
        /// 
        /// </summary>
        public CustomEase customEase;

        /// <summary>
        /// Tween duration in seconds.
        /// </summary>
        public float duration;

        /// <summary>
        /// Tween delay in seconds.
        /// </summary>
        public float delay;

        internal uint _displayLockToken;
        internal GTweener _tweener;

        public GearTweenConfig()
        {
            tween = true;
            easeType = EaseType.QuadOut;
            duration = 0.3f;
            delay = 0;
        }
    }
}
