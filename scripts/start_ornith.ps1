# Ornith-1.5-9B (qwen35, Q4_K_M) on RTX 4060 Laptop 8GB — fastest llama.cpp CUDA setup
$ErrorActionPreference = 'Stop'
$Bin = 'D:\llama-cpp\llama-server.exe'
$Model = 'D:\AI_Models\Ornith-1.5-9B-CRACK-Q4_K_M.fixed.gguf'

& $Bin `
  -m $Model `
  --host 127.0.0.1 `
  --port 8080 `
  -ngl 99 `
  -fa on `
  -c 131072 `
  -np 1 `
  -ctk q4_0 `
  -ctv q4_0 `
  --reasoning-format deepseek `
  --reasoning-budget -1 `
  --temp 0.6 `
  --top-p 0.95 `
  --top-k 20 `
  --min-p 0.0 `
  --presence-penalty 1.5 `
  --frequency-penalty 0.0 `
  --repeat-penalty 1.0 `
  --repeat-last-n 512 `
  --path "D:\llama-cpp" `
  --alias ornith-1.5-9b
