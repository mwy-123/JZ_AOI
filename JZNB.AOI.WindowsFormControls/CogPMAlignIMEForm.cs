using Cognex.VisionPro.Implementation.Internal;
using Cognex.VisionPro;
using Cognex.VisionPro.PMAlign;
using System.ComponentModel;
using System.Reflection;
using Cognex.VisionPro.Display;

namespace JZNB.AOI.WindowsFormControls
{
    /// <summary>
    /// 模板掩膜窗口，VP源码扣下，因为属于内部控件
    /// </summary>
    public class CogPMAlignIMEForm : CogImageMaskEditorForm
    {
        private CogPMAlignTool mSubject;

        private CogPMAlignPattern mPattern;

        private IContainer components;

        private CogImageMaskEditorArgs Args => (CogImageMaskEditorArgs)mArgs;

        public CogPMAlignIMEForm() : base(new CogImageMaskEditorArgs())
        {
            InitializeComponent();
            CogColorConstants[] colors = new CogColorConstants[1]
            {
            CogColorConstants.Yellow
            };
            byte[] pixels = new byte[1]
            {
            64
            };
            string[] tooltips = new string[1]
            {
			//CogPMAlignEditV2.LocalizeString("RkImageMaskDontCareWithClutter")
			"fdsda"
            };
            imeControl.SetCustomColors(colors, pixels, tooltips);
            for (byte b = 1; b < byte.MaxValue; b = (byte)(b + 1))
            {
                CogColorConstants color;
                CogMaskGraphicTransparencyConstants transparency;
                if (b < 64)
                {
                    color = CogColorConstants.DarkRed;
                    transparency = CogMaskGraphicTransparencyConstants.Half;
                }
                else if (b < 128)
                {
                    color = CogColorConstants.Yellow;
                    transparency = CogMaskGraphicTransparencyConstants.Half;
                }
                else if (b < 192)
                {
                    color = CogColorConstants.Red;
                    transparency = CogMaskGraphicTransparencyConstants.None;
                }
                else
                {
                    color = CogColorConstants.Yellow;
                    transparency = CogMaskGraphicTransparencyConstants.Full;
                }
                imeControl.SetColorAndTransparencyMap(b, color, transparency);
                // 获取CogImageMaskEditV2类型
                Type type = typeof(CogImageMaskEditV2);

                // 获取私有字段"cogDisplay1"
                FieldInfo field = type.GetField("cogDisplay1", BindingFlags.NonPublic | BindingFlags.Instance);

               if(null != field)
                {
                    // 获取私有字段的值
                    var cogDisplay1Value = field.GetValue(imeControl) as CogDisplay;
                    if(null != cogDisplay1Value)
                    {
                        cogDisplay1Value.AutoFit = true;
                    }
                }
            }
        }

        /// <summary>
        /// 设置掩膜对应的工具
        /// </summary>
        /// <param name="subject"></param>
        public void SetSubjectAndInitialize(CogPMAlignTool subject)
        {
            DetachHandlers();
            mSubject = subject;
            mPattern = ((mSubject != null) ? mSubject.Pattern : null);
            Args.SetToolName((mSubject != null) ? mSubject.Name : typeof(CogPMAlignTool).Name);
            Args.SetImage((mPattern != null) ? mPattern.TrainImage : null);
            Args.SetMask((mPattern != null) ? mPattern.TrainImageMask : null);
            int x = (mPattern != null) ? mPattern.TrainImageMaskOffsetX : 0;
            int y = (mPattern != null) ? mPattern.TrainImageMaskOffsetY : 0;
            Args.SetMaskOffset(new Point(x, y));
            AttachHandlers();
        }

        protected override void SetShowToolTips(bool showToolTips)
        {
            Args.SetShowToolTips(showToolTips);
        }

        /// <summary>
        /// 绑定工具发生更改时的事件处理
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void mSubject_Changed(object sender, CogChangedEventArgs e)
        {
            if ((e.StateFlags & 8) != 0)
            {
                Args.SetToolName((mSubject != null) ? mSubject.Name : typeof(CogPMAlignTool).Name);
            }
            if ((e.StateFlags & CogPMAlignTool.SfPattern) != 0)
            {
                DetachHandlers();
                mPattern = ((mSubject != null) ? mSubject.Pattern : null);
                AttachHandlers();
                Args.SetImage((mPattern != null) ? mPattern.TrainImage : null);
                Args.SetMask((mPattern != null) ? mPattern.TrainImageMask : null);
                int x = (mPattern != null) ? mPattern.TrainImageMaskOffsetX : 0;
                int y = (mPattern != null) ? mPattern.TrainImageMaskOffsetY : 0;
                Args.SetMaskOffset(new Point(x, y));
            }
        }

        /// <summary>
        /// 模板改变的事件处理
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void mPattern_Changed(object sender, CogChangedEventArgs e)
        {
            if ((e.StateFlags & CogPMAlignPattern.SfTrainImage) != 0)
            {
                Args.SetImage((mPattern != null) ? mPattern.TrainImage : null);
            }
            if ((e.StateFlags & CogPMAlignPattern.SfTrainImageMask) != 0)
            {
                Args.SetMask((mPattern != null) ? mPattern.TrainImageMask : null);
            }
            if ((e.StateFlags & (CogPMAlignPattern.SfTrainImageMaskOffsetX | CogPMAlignPattern.SfTrainImageMaskOffsetY)) != 0)
            {
                int x = (mPattern != null) ? mPattern.TrainImageMaskOffsetX : 0;
                int y = (mPattern != null) ? mPattern.TrainImageMaskOffsetY : 0;
                Args.SetMaskOffset(new Point(x, y));
            }
        }

        /// <summary>
        /// 注册事件
        /// </summary>
        private void AttachHandlers()
        {
            if (mSubject != null)
            {
                mSubject.Changed += mSubject_Changed;
            }
            if (mPattern != null)
            {
                mPattern.Changed += mPattern_Changed;
            }
        }

        /// <summary>
        /// 取消监听事件
        /// </summary>
        private void DetachHandlers()
        {
            if (mSubject != null)
            {
                mSubject.Changed -= mSubject_Changed;
            }
            if (mPattern != null)
            {
                mPattern.Changed -= mPattern_Changed;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null)
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            base.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
        }
    }
}




