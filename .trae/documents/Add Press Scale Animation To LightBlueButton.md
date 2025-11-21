## 目标
- 在 `LightBlueButton` 模板中，按钮被点击（IsPressed=True）时整体轻微放大，并在释放时平滑恢复原始大小。

## 技术方案
- 在模板根元素（建议是 `Border x:Name="border"` 或外层容器）上添加 `RenderTransformOrigin="0.5,0.5"` 和 `ScaleTransform`。
- 使用 `ControlTemplate.Triggers` 中的 `Trigger` 对 `IsPressed=True` 编写 `EnterActions/ExitActions`，通过 `Storyboard` 动画 `ScaleTransform.ScaleX/ScaleY`。
- 采用 `RenderTransform`（非 `LayoutTransform`）以获得更佳性能与避免布局抖动；加入 `EasingFunction` 提升手感。

## 具体修改（示例片段）
- 在模板的 `Border` 上：
```
<Border x:Name="border" ... RenderTransformOrigin="0.5,0.5">
  <Border.RenderTransform>
    <ScaleTransform ScaleX="1" ScaleY="1"/>
  </Border.RenderTransform>
  ...
</Border>
```
- 在 `IsPressed` 触发器中加入动画：
```
<Trigger Property="IsPressed" Value="True">
  <Trigger.EnterActions>
    <BeginStoryboard>
      <Storyboard>
        <DoubleAnimation Storyboard.TargetName="border"
                         Storyboard.TargetProperty="(UIElement.RenderTransform).(ScaleTransform.ScaleX)"
                         To="1.08" Duration="0:0:0.08">
          <DoubleAnimation.EasingFunction>
            <CubicEase EasingMode="EaseOut"/>
          </DoubleAnimation.EasingFunction>
        </DoubleAnimation>
        <DoubleAnimation Storyboard.TargetName="border"
                         Storyboard.TargetProperty="(UIElement.RenderTransform).(ScaleTransform.ScaleY)"
                         To="1.08" Duration="0:0:0.08">
          <DoubleAnimation.EasingFunction>
            <CubicEase EasingMode="EaseOut"/>
          </DoubleAnimation.EasingFunction>
        </DoubleAnimation>
      </Storyboard>
    </BeginStoryboard>
  </Trigger.EnterActions>
  <Trigger.ExitActions>
    <BeginStoryboard>
      <Storyboard>
        <DoubleAnimation Storyboard.TargetName="border"
                         Storyboard.TargetProperty="(UIElement.RenderTransform).(ScaleTransform.ScaleX)"
                         To="1" Duration="0:0:0.12">
          <DoubleAnimation.EasingFunction>
            <CubicEase EasingMode="EaseOut"/>
          </DoubleAnimation.EasingFunction>
        </DoubleAnimation>
        <DoubleAnimation Storyboard.TargetName="border"
                         Storyboard.TargetProperty="(UIElement.RenderTransform).(ScaleTransform.ScaleY)"
                         To="1" Duration="0:0:0.12">
          <DoubleAnimation.EasingFunction>
            <CubicEase EasingMode="EaseOut"/>
          </DoubleAnimation.EasingFunction>
        </DoubleAnimation>
      </Storyboard>
    </BeginStoryboard>
  </Trigger.ExitActions>
  <!-- 保留现有背景/边框/前景的 Setter -->
</Trigger>
```

## 验证
- 在界面点击按钮观察轻微放大（约 8%）与平滑回弹；悬浮与按下的颜色变化仍正常。
- 可根据需要微调放大比例与动画时长/缓动函数。

## 兼容
- 方案不依赖外部库；仅修改样式 XAML。
- 不影响现有 `SvgViewbox` 图标显示与文本绑定。