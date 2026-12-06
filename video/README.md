# 演示视频

| 文件 | 内容 | 时长 | 体积 |
| --- | --- | --- | --- |
| `task1-script-animation.mp4` | 任务一：脚本驱动动画。悬浮球、波浪阵列、键盘控制的小球，Inspector 展开脚本参数 | 00:57 | 4 MB |
| `task2-physics.mp4` | 任务二：物理交互场景。箱堆、弹力球、冰面斜坡、旋转挡板，投球对比材质 | 00:55 | 5 MB |

两段合计约 9 MB，远低于 GitHub 单个文件 100 MB 的上限。

## 关于压缩

原始录屏是 2544×1440、17.5 Mbps，分别 120 MB 和 114 MB，直接推送会被 GitHub 拒绝。这个目录里放的是重编码版本，参数为：保持 2544×1440 原始分辨率、H.264 CRF 20、preset slow、音频 AAC 128 kbps。

画质损失经过量化对比：两段视频与原始录屏的 SSIM 分别为 0.998 和 0.997，PSNR 分别为 46.5 dB 和 42.8 dB，属于肉眼无法分辨的差异，Inspector 里的细小参数文字依然清晰。

补录后如需重新压缩，命令如下：

```bash
ffmpeg -i 原始录屏.mp4 -c:v libx264 -crf 20 -preset slow -c:a aac -b:a 128k -movflags +faststart 输出.mp4
```

`-movflags +faststart` 会把索引移到文件头部，网页端才能边下边播，这个参数不要漏。
