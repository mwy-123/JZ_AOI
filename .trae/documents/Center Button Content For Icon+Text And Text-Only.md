## 目标

* 使 LightBlueButton 模板在两种情况都居中：

  * 同时有图标和文字 → 图标与文字整体居中

  * 仅有文字 → 文字居中显示

## 修改方案

1. 替换容器

* 将模板中的 `DockPanel` 改为 `StackPanel`，`Orientation="Horizontal"`，`HorizontalAlignment="Center"`，`VerticalAlignment="Center"`，让图标与文字作为一个整体在中间对齐。

1. 图标显示与间距

* 保留 `SvgViewbox` 的 `Source` 绑定到按钮的 `Tag`。

* 增加模板触发器：当 `Tag` 为 `null` 时，将 `BtnIcon.Visibility=Collapsed`，并把文字的 `Margin` 从 `5,0,0,0` 改为 `0`，避免没有图标时文字产生右偏。

## 具体改动（片段）

* 容器替换：

```
<StackPanel HorizontalAlignment="Center" VerticalAlignment="Center" Orientation="Horizontal">
  <sv:SvgViewbox x:Name="BtnIcon" Width="{TemplateBinding FontSize}" Height="{TemplateBinding FontSize}" Stretch="Uniform" Source="{Binding Tag, RelativeSource={RelativeSource TemplatedParent}}"/>
  <TextBlock x:Name="BtnText" Text="{TemplateBinding Content}" FontSize="{TemplateBinding FontSize}" FontWeight="Bold" Foreground="{TemplateBinding Foreground}" VerticalAlignment="Center" HorizontalAlignment="Center" Margin="5,0,0,0"/>
</StackPanel>
```

* 触发器：

```
<Trigger Property="Tag" Value="{x:Null}">
  <Setter TargetName="BtnIcon" Property="Visibility" Value="Collapsed"/>
  <Setter TargetName="BtnText" Property="Margin" Value="0"/>
</Trigger>
```

## 兼容与保留

* 保留现有按下放大动画、悬浮/按下颜色变化。

* 不修改 \`Svg

