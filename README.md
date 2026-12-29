# Ornith-1.5-9B-CRACK — تشغيل محلي عبر llama.cpp (Windows / CUDA)

مستودع كامل لإعداد وتشغيل النموذج المحلي **Ornith-1.5-9B-CRACK** (نسخة abliterated من Ornith-1.5-9B) على جهاز Windows بكرت شاشة NVIDIA صغير (8GB VRAM)، مع **تفكير (Thinking) مفعّل** وسياق **131,072** token، وتكامل جاهز مع OpenCode.

> **مهم:** أوزان الـ GGUF (حوالي 5.63GB) **غير مرفوعة في هذا المستودع** لأن GitHub لا يسمح بملفات بهذا الحجم في المستودعات العادية (الحد 100MB للملف / 2GB لأصول Releases). المستودع يحتوي كل ملفات التشغيل، المصدر، الإعدادات، والتعليمات بالكامل، مع طرق تحميل النموذج بنقرة.

---

## 1) نظرة سريعة

| العنصر | القيمة |
|---|---|
| النموذج | `Ornith-1.5-9B-CRACK-Q4_K_M.fixed.gguf` (Qwen3.5 / qwen35 — هجين GatedDeltaNet + Attention) |
| المصدر الأصلي | [`ornith-ai/Ornith-1.5-9B`](https://huggingface.co/ornith-ai/Ornith-1.5-9B) (MIT) |
| نسخة CRACK (abliterated) | [`dealignai/Ornith-1.5-9B-UNCENSORED-GGUF`](https://huggingface.co/dealignai/Ornith-1.5-9B-UNCENSORED-GGUF) (MIT) |
| التكميم | `Q4_K_M` — ‏5.63GB على القرص |
| محرك الاستدلال | `llama-server.exe` — CUDA 13.5، build **b13368** أو أحدث |
| المنفذ | `http://127.0.0.1:8080` (OpenAI-compatible API: `/v1/chat/completions`) |
| السياق | `131072` tokens، KV cache `q4_0` (K و V)، Flash Attention ON، كل الطبقات على GPU (`-ngl 99`) |
| التفكير | **مفعّل** — `--reasoning-budget -1` (غير محدود) + `enable_thinking: true` في OpenCode |
| الاستدلال المرئي (اختياري) | `mmproj-Ornith-1.5-9B-f16.gguf` من نفس مستودع التحميل |

**أهم ميزة في الإعداد ده:** النموذج مبني أصلاً على التفكير (reasoning) والـ agentic coding، والنسخة الحالية تشغّله مع التفكير الكامل (بدون حد) مع الحفاظ على سياق 131K.

---

## 2) المتطلبات

- Windows 10/11 x64.
- NVIDIA GPU بـ **8GB VRAM** على الأقل (الإعداد مُختبر على: RTX 4060 Laptop 8GB + 16GB RAM + Core i7-13650HX).
- [llama.cpp Windows CUDA build](https://github.com/ggml-org/llama.cpp/releases) — build `b13368` أو أحدث، مع ملفات CUDA runtime (`cudart-llama-bin-win-cuda-13.5-x64.zip`).
- النموذج: ملف GGUF من [dealignai/Ornith-1.5-9B-UNCENSORED-GGUF](https://huggingface.co/dealignai/Ornith-1.5-9B-UNCENSORED-GGUF).
- (اختياري) [OpenCode Desktop](https://opencode.ai) لاستخدام النموذج كـ agent محلي عبر `config/opencode.provider.llamacpp.json`.
- (اختياري) .NET Framework 4.x لإعادة بناء الـ Launcher (متوفر افتراضياً في Windows عبر `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`).

---

## 3) التشغيل الآن — خطوة بخطوة

### الخطوة 1: تحميل النموذج

الملف مطلوب في: `D:\AI_Models\Ornith-1.5-9B-CRACK-Q4_K_M.fixed.gguf`

**الطريقة الأسهل (سكربت جاهز):**

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\download-model.ps1
```

**أو يدوياً بأداة `hf` (‏Hugging Face CLI):**

```powershell
pip install -U "huggingface_hub[cli]"
hf download dealignai/Ornith-1.5-9B-UNCENSORED-GGUF Ornith-1.5-9B-CRACK-Q4_K_M.gguf --local-dir D:\AI_Models
Rename-Item D:\AI_Models\Ornith-1.5-9B-CRACK-Q4_K_M.gguf D:\AI_Models\Ornith-1.5-9B-CRACK-Q4_K_M.fixed.gguf
```

**أو يدوياً بروابط مباشرة:**

```powershell
Invoke-WebRequest -Uri "https://huggingface.co/dealignai/Ornith-1.5-9B-UNCENSORED-GGUF/resolve/main/Ornith-1.5-9B-CRACK-Q4_K_M.gguf" -OutFile "D:\AI_Models\Ornith-1.5-9B-CRACK-Q4_K_M.fixed.gguf"
```

> **ليه الاسم `.fixed.gguf`؟** لأن النسخة المحلية مضاف لها قالب محادثة معدّل يدعم الرسائل متعددة الوسائط (صور/فيديو) — تجد القالب في `model/chat_template.fixed.jinja` (والأصلي في `model/chat_template.orig.jinja` للمقارنة). لو حمّلت الملف الأصلي كما هو:
> - للنص فقط: سمّه `Ornith-1.5-9B-CRACK-Q4_K_M.fixed.gguf` كما في الأوامر أعلاه، أو عدّل `$Model` في `scripts/start_ornith.ps1` و`ModelPath` في `launcher/OrnithLauncher.cs`.
> - للرؤية (صور): نزّل أيضاً `mmproj-Ornith-1.5-9B-f16.gguf` من نفس المستودع.

### الخطوة 2: تجهيز llama.cpp

ضع ملفات llama.cpp (من zip الـ CUDA release: `llama-server.exe`، `llama.dll`، `ggml-*.dll`، `cudart`، إلخ) في `D:\llama-cpp\`.

### الخطوة 3: تشغيل السيرفر

**الطريقة اليدوية:**

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File D:\llama-cpp\start_ornith.ps1
```

أو بالضغط المزدوج على:

```
D:\llama-cpp\run_ornith.bat
```

**أو بواجهة الـ Launcher (اختياري):** شغّل `Ornith Local.exe` (مُجمَّع من `launcher/OrnithLauncher.cs`) — يوقظ السيرفر، يعرض الحالة، ويحدّث حدود السياق تلقائياً في إعدادات OpenCode.

> **المسارات:** السكربتات والـ Launcher مكتوبة بمسارات ثابتة `D:\llama-cpp\...` و `D:\AI_Models\...`. لو غيّرت أماكن الملفات، عدّل:
> - `scripts/start_ornith.ps1`: المتغيرين `$Bin` و `$Model`
> - `launcher/OrnithLauncher.cs`: الثوابت `LlamaDir` / `ServerExe` / `ModelPath` (ثم أعد البناء — انظر القسم 7)

### الخطوة 4: التأكد إن السيرفر شغال (اختبار سريع)

```powershell
Invoke-RestMethod http://127.0.0.1:8080/health
```

اختبار التفكير + الإجابة:

```powershell
$body = @{
  model = 'ornith-1.5-9b'
  messages = @(@{ role = 'user'; content = 'What is 17 * 23? Answer briefly.' })
  chat_template_kwargs = @{ enable_thinking = $true }
  max_tokens = 400
} | ConvertTo-Json -Depth 6

$r = Invoke-RestMethod -Uri 'http://127.0.0.1:8080/v1/chat/completions' -Method Post -ContentType 'application/json' -Body $body
$r.choices[0].message.reasoning_content   # نص التفكير (لازم يكون موجود)
$r.choices[0].message.content             # الإجابة النهائية
```

### الخطوة 5: ربط OpenCode (اختياري)

1. في `C:\Users\DELL\.config\opencode\opencode.json`، أضف/حدّث قسم `llamacpp` داخل `providers` كما في `config/opencode.provider.llamacpp.json` (أو انسخ الملف كاملاً إذا كانت إعداداتك فارغة).
2. لإعداد الـ agent المحلي الاختياري: انظر `config/opencode.local-agent.json`.
3. **أعد تشغيل OpenCode Desktop** (الإعدادات تُقرأ عند البدء).
4. اختر الموديل `llamacpp/ornith-1.5-9b` أو الـ agent `local`.

للاستخدام مع أي عميل آخر متوافق مع OpenAI: `baseURL = http://127.0.0.1:8080/v1`، `apiKey = local` (أي قيمة)، `model = ornith-1.5-9b`.

---

## 4) الإعدادات المعتمدة (المهمة)

### أمر السيرفر الحالي

```powershell
D:\llama-cpp\llama-server.exe -m "D:\AI_Models\Ornith-1.5-9B-CRACK-Q4_K_M.fixed.gguf" `
  --host 127.0.0.1 --port 8080 -ngl 99 -fa on -np 1 -c 131072 -ctk q4_0 -ctv q4_0 `
  --reasoning-format deepseek --reasoning-budget -1 `
  --temp 0.6 --top-p 0.95 --top-k 20 --min-p 0.0 --presence-penalty 1.5 `
  --frequency-penalty 0.0 --repeat-penalty 1.0 --repeat-last-n 512 `
  --path "D:\llama-cpp" --alias ornith-1.5-9b
```

| الفلاغ | القيمة | ليه؟ |
|---|---|---|
| `-ngl 99` | كل الطبقات على GPU | أقصى سرعة ممكنة |
| `-fa on` | Flash Attention | أسرع وأقل استهلاكاً للذاكرة |
| `-c 131072` | سياق 128K | مطلوب للشغل الطويل والـ agentic |
| `-ctk q4_0 -ctv q4_0` | KV cache مضغوط 4-bit | يخلّي 131K يدخل في 8GB (q8_0 كان هيطلع للـ CPU) |
| `-np 1` | سلوت واحد | يوفّر الذاكرة |
| `--reasoning-format deepseek` | صيغة فصل التفكير | يرجّع `reasoning_content` |
| `--reasoning-budget -1` | تفكير بلا حد | **مهم:** ‏`0` كانت بتعطّل التفكير تماماً |
| `--temp 0.6 --top-p 0.95 --top-k 20` | sampling | مضبوط للكود والـ agent |
| `--presence-penalty 1.5` | عقوبة الحضور | تقليل التكرار |
| `--path "D:\llama-cpp"` | مجلد واجهة الويب | واجهة محادثة على `http://127.0.0.1:8080/` |
| `--alias ornith-1.5-9b` | اسم الموديل في API | يُستخدم في الطلبات |

### إعداد OpenCode

- `chat_template_kwargs.enable_thinking = true` — بدونه OpenCode كان بيطفّي التفكير لكل طلب حتى لو السيرفر مفتوح.
- `reasoningField: reasoning_content` لعرض التفكير.
- `limit.context = 126976` و `limit.input = 122880` (لا تتجاوز 131072 الفعلي في السيرفر)، `limit.output = 4096`.
- الـ Launcher يحدّث `limit` تلقائياً حسب البروفايل المختار (131K مع KV q4_0، أو 65K مع KV q8_0).

---

## 5) الأداء (قياسات محلية على RTX 4060 Laptop 8GB)

`llama-bench` مع Flash Attention وكل الطبقات على GPU و Q4_K_M:

| KV cache | السياق | Prompt (pp512) | التوليد (tg64) |
|---|---|---|---|
| q8_0 | 0 | 2178 tok/s | 45.0 tok/s |
| q8_0 | 65,536 | 1337 tok/s | 33.8 tok/s |
| q4_0 | 0 | 2069 tok/s | 44.9 tok/s |
| q4_0 | 65,536 | 1349 tok/s | 32.9 tok/s |
| q4_0 | 131,072 | 960 tok/s | 26.1 tok/s |

- مع 131K سياق: استهلاك VRAM ≈ 7.1GB من 8GB.
- **مع تفعيل التفكير:** الردود تاخد وقت أطول لأن النموذج بيولّد tokens تفكير إضافية قبل الإجابة (الاستهلاك من نفس ميزانية الـ output).

---

## 6) هيكل المستودع

```
ornith-1.5-9b-local/
├─ README.md                              ← هذا الملف
├─ LICENSE                                ← MIT
├─ .gitignore
├─ config/
│  ├─ opencode.provider.llamacpp.json     ← قسم provider لموديل ornith-1.5-9b (مع enable_thinking: true)
│  └─ opencode.local-agent.json           ← تعريف agent "local" (اختياري)
├─ launcher/
│  └─ OrnithLauncher.cs                   ← مصدر واجهة التشغيل (WinForms) — يُجمَّع بـ csc
├─ model/
│  ├─ chat_template.fixed.jinja           ← قالب المحادثة المعدّل (يدعم الصور/الفيديو + التفكير)
│  └─ chat_template.orig.jinja            ← القالب الأصلي (للرجوع/المقارنة)
└─ scripts/
   ├─ start_ornith.ps1                    ← التشغيل اليدوي الموصى به
   ├─ run_ornith.bat                      ← تشغيل بالضغط المزدوج
   └─ download-model.ps1                  ← سكربت تحميل GGUF من Hugging Face
```

---

## 7) إعادة بناء الـ Launcher من المصدر

```powershell
& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /codepage:65001 `
  /out:"D:\llama-cpp\launcher\OrnithLocal.new.exe" `
  /r:System.Windows.Forms.dll /r:System.Drawing.dll `
  "D:\llama-cpp\launcher\OrnithLauncher.cs"
```

ثم انسخ `OrnithLocal.new.exe` إلى سطح المكتب باسم `Ornith Local.exe`. (أوقف أي نسخة شغالة من `Ornith Local.exe` قبل الاستبدال.)

مميزات الـ Launcher:
- بروفايلان للسياق: **131,072** ‏(KV q4_0) و **65,536** ‏(KV q8_0).
- يوقف أي `llama-server` قديم ويشغّل الجديد ويوجّه السجل إلى `D:\llama-cpp\logs\server-YYYYMMDD-HHMMSS.log`.
- ينتظر `/health` ثم يفتح OpenCode (يمكن تعطيله بـ `--no-open`).
- يحدّث `limit.context` و `limit.input` في `opencode.json` تلقائياً.

---

## 8) استكشاف الأخطاء

| المشكلة | الحل |
|---|---|
| السيرفر مش بيقلع | راجع آخر سجل في `D:\llama-cpp\logs\` — غالباً المسار `ModelPath` غلط أو ملفات CUDA منقوصة |
| المنفذ 8080 مشغول | أوقف `llama-server` القديم (أو زر "إيقاف السيرفر" في الـ Launcher) |
| Out of memory | استخدم بروفايل 65K ‏(KV q8_0) أو قلّل `-c`؛ شغّل الـ `-ctk/-ctv q4_0` |
| مفيش `reasoning_content` | تأكد إن `--reasoning-budget -1` في أمر السيرفر، و`enable_thinking: true` في إعداد OpenCode، ثم **أعد تشغيل OpenCode** |
| OpenCode شايف سياق أقل/أكتر | أعد تشغيل OpenCode بعد تغيير `limit.context` (الـ Launcher بيحدّثه) |
| ردود غريبة/متكررة | جرّب `--temp 0.7` أو قلّل `--presence-penalty` إلى `1.0` |
| بطء شديد | تأكد إن `-ngl 99 -fa on` مفعّلين وإن مفيش برامج تانية على الـ GPU |

---

## 9) التعديلات على الإعداد الأصلي (سجل التغييرات)

1. **تفعيل التفكير:** ‏`--reasoning-budget 0` → `--reasoning-budget -1` في `start_ornith.ps1` و `OrnithLauncher.cs`، و `enable_thinking: false` → `true` في إعداد OpenCode. السياق 131,072 لم يتغير.
2. **قالب المحادثة:** نسخة `.fixed.gguf` تستخدم `chat_template.fixed.jinja` الذي يضيف دعم الرسائل متعددة الوسائط (صور/فيديو) فوق القالب الأصلي.
3. **الـ Launcher:** بروفايلات السياق، إدارة السيرفر والسجل، ومزامنة حدود OpenCode.

---

## 10) الرخصة والإسناد

- **Ornith-1.5-9B** — ‏[ornith-ai](https://huggingface.co/ornith-ai/Ornith-1.5-9B) — رخصة MIT.
- **Ornith-1.5-9B-CRACK / UNCENSORED GGUF** — ‏[dealignai](https://huggingface.co/dealignai/Ornith-1.5-9B-UNCENSORED-GGUF) — رخصة MIT موروثة.
- سكربتات وإعدادات هذا المستودع — رخصة MIT (انظر `LICENSE`).

> هذا نموذج غير مقيّد (abliterated)؛ المسؤولية عن المخرجات واستخدامها مسؤولية المستخدم، وتُطبَّق القوانين المعتادة على المحتوى غير القانوني.
