# STranslate Ollama OCR 插件

基于 [Ollama](https://ollama.com/) 视觉模型的 STranslate OCR 插件。

## 📦 安装

1. 下载最新的 `.spkg` 文件（在 [Releases](https://github.com/STranslate/STranslate.Plugin.Ocr.Ollama/releases) 页面）
2. 在 STranslate 中进入 **设置** → **插件** → **安装插件**
3. 选择下载的 `.spkg` 文件并重启 STranslate

## 前置条件

需要本地安装并运行 [Ollama](https://ollama.com/)，并拉取至少一个视觉模型：

```bash
ollama pull gemma3
```

可选模型示例：

```bash
ollama pull qwen2.5vl
ollama pull llava
```

## 提示词模板

内置两套 OCR 提示词：

- **Md & Latex**：适合数学公式、表格、Markdown 场景
- **文本识别**：纯文本提取

提示词变量：`$target`（目标输出语言）

## 📄 许可证

[MIT](LICENSE)
