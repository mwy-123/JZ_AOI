## 目标
- 在样式 `LightBlueButton` 中使用单张 SVG 图标并正确显示文本。
- 保持悬浮/按下的背景/边框视觉效果；不再切换多态图标。

## 修改方案
1) 样式模板改用 SVG 控件
- 将模板中的 `<Image x:Name="BtnIcon" .../>` 替换为 `<sv:SvgViewbox x:Name="BtnIcon" Width="{TemplateBinding FontSize}" Height="{TemplateBinding FontSize}" Stretch="Uniform"/>`。
- 在 `IsLoaded` 触发器中把 `BtnIcon.Source` 设置为按钮的 `Tag`：
  - `<Setter TargetName="BtnIcon" Property="Source" Value="{Binding Tag, RelativeSource={RelativeSource TemplatedParent}}"/>`
- 保持 `IsMouseOver/IsPressed` 的背景与边框变化，不再设置图标切换。
- 文本仍用 `<TextBlock Text="{TemplateBinding Content}" .../>`。

2) XAML 使用与资源路径
- 在 `AlarmMainUC.xaml` 中继续 `Style="{DynamicResource LightBlueButton}"`、`Content="{DynamicResource AllAlarm}"`。
- 将 `Tag` 改为 pack URI 或相对资源路径，而不是绝对磁盘路径：
  - 例：`Tag="pack://application:,,,/JZNB.AOI.Alarm;component/Images/baojing.svg"`（图标作为 Resource）
  - 或 `Tag="/JZNB.AOI.Alarm;component/Images/baojing.svg"` 也可
- 确认 `baojing.svg` 的 Build Action 为 `Resource`（或 `Content` 并复制到输出），否则 URI 无法解析。

3) 文本资源检查
- 既然已有 `AllAlarm` 资源，确保该资源字典已合并到 `Application.Resources` 或页面的 `MergedDictionaries`。若文本仍不显示，可临时改为常量文本排查作用域。

## 验证
- 运行界面，按钮显示白色文本与蓝色背景，图标为单张 SVG；鼠标悬浮/按下背景与边框变化，图标保持不变。
- 若图标不显示，检查 SVG 路径是否为有效 pack URI、文件是否被编译为 Resource/Content 并可被加载。