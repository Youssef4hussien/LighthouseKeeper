# شرح المشروع للمناقشة – Lighthouse Keeper: Last Signal

> المصطلحات التقنية بالإنجليزية عمدًا (زي ما بتتقال في المناقشة). كل الأسماء تحت هي أسماء حقيقية في الكود.
> **ملاحظة صدق:** الكود اتكتب كامل لكن لم يتم تشغيله أو اختباره بعد (بيئة التطوير ما فيهاش .NET). حالة الاختبار الحقيقية في آخر الملف وبتتحدث بعد ما تشغّله.

## 1. نظرة عامة
لعبة 2D من فوق (top-down) بـ C# + OpenTK + OpenGL 3.3 Core. اللاعب بيتحكم في شعاع منارة، والسفن لازم تتنوّر عشان تمشي في مسار آمن للميناء وتتفادى الصخور. كل حاجة بتترسم بـ primitives (Points / Lines / Triangles / Triangle Fan) من غير أي texture أو asset خارجي.

## 2. إزاي OpenGL شغال هنا
1. `Program.cs` بيطلب context بإصدار 3.3 Core Profile (من غير fixed pipeline).
2. `Shader.cs` بيعمل compile لـ vertex shader وfragment shader ويربطهم (link) في program.
   - Vertex shader: `gl_Position = uProjection * vec4(aPos,0,1)` ويمرّر اللون `vColor` (يتعمله interpolation في الـ rasterizer = vertex colors/gradients) وحجم النقطة.
   - Fragment shader: بيطلّع اللون، ولو primitive نقطة بيعملها دايرة ناعمة بـ `gl_PointCoord` و`discard`.
3. `Renderer2D` بيجمّع كل الـ vertices (x,y,r,g,b,a,size) في array على الـ CPU، وبيرفعها لـ VBO واحد ديناميكي بـ `glBufferSubData` ويرسم بـ `glDrawArrays`. الـ draw calls اللي من نفس نوع الـ primitive بتتدمج في batch واحد؛ الـ Triangle Fan بيترسم لوحده لأن الـ fan مش ينفع يتدمج.
4. `Camera` بيعمل orthographic projection (`Matrix4.CreateOrthographicOffCenter(0,1280,0,720)`) وviewport بنسبة 16:9 (letterbox) عشان الدواير تفضل دواير.

## 3. إزاي OpenTK مستخدم
- `GameWindow` (في `LighthouseWindow`): النافذة والـ context وحلقة اللعبة (`OnLoad/OnUpdateFrame/OnRenderFrame`).
- `OpenTK.Graphics.OpenGL4.GL`: استدعاءات OpenGL (VAO, VBO, shaders, blending, draw).
- `OpenTK.Mathematics`: `Vector2`, `Matrix4`, `Color4`.
- `KeyboardState` من الـ window بيتحوّل في `InputManager` لأفعال (held / pressed).

## 4. الـ Primitives
| Primitive | بيترسم بإيه |
|---|---|
| Points | `Renderer2D.Point` – نجوم، رغوة، شرر، أضواء السفن، أعمدة سور المنارة |
| Lines | `Renderer2D.Line` – المطر، حبال الصاري، حدود الصخور، خطوط الرصيف |
| Triangles | `Triangle`, `Quad`, `QuadPoints` – شرائط الموج، أجزاء الصخور، شرائط البرج |
| Triangle Fan | `BeginFan/FanVertex/EndFan`, `Ellipse`, `Circle`, `PolygonFan` – مخروط الضوء، السحب، هيكل السفينة، الجزيرة |

ملاحظة: خطوط GL التقيلة (`glLineWidth > 1`) مش مضمونة في core profile، فالخطوط السميكة (`ThickLine`) بتتعمل من مثلثين.

الأشكال الهندسية: Line، Circle/Ellipse (fan بـ cos/sin)، Triangle، وCustom polygon: `FillPolygon` بتستخدم **Ear Clipping** للأشكال المقعرة، و`PolygonFan` للأشكال النجمية (الصخور، الجزيرة، الهيكل).

## 5. الـ Vertex Colors
كل vertex ليه RGBA. الـ GPU بيعمل interpolation للّون جوه المثلث، فبنحصل على gradients من غير texture:
- البحر: `Quad` بأربع ألوان للزوايا + شرائط موج لونها يتلاشى للشفاف.
- الشعاع: رأس الـ fan (عند المصباح) شفافيته عالية والحافة alpha=0.
- السحب: مركز الـ ellipse غامق وحافته alpha=0.
- الصخور: كل facet مثلث بلون مختلف حسب اتجاه الإضاءة.

## 6. الـ Transformations
`Transform2D` هو مصفوفة affine 2×3 (جزء من 3×3 homogeneous). التركيب `A * B` يطبّق B الأول ثم A. الـ `Renderer2D` عنده stack (`Push/Pop`) وبيضرب كل vertex في المصفوفة الحالية على الـ CPU قبل الرفع.
- **Translation**: `Translate(dx,dy)`. السفن: `Position += velocity * dt`. السحب بتتحرك مع الرياح. العوامات (buoys) بتتحرك بـ sin/cos. اهتزاز الشاشة عند الغرق (`GameManager.DrawWorld`).
- **Rotation**: `Rotate(θ)` = [cos −sin; sin cos]. الشعاع (`LightBeam.Draw`: `Translate(origin) * Rotate(angle)` والمخروط مبني ناحية +X)، عدسة المصباح، واتجاه السفينة (`Ship.Update` بيلف تدريجيًا بسرعة دوران محدودة).
- **Scaling**: `Scale(sx,sy)`. مدى وعرض الشعاع (الطقس + زرار Shift + وهج عند الإضاءة)، نبض السفينة المضاءة، سعة الموج حسب الطقس، حلقات الرغوة حوالين الصخور.
- **Reflection**: مصفوفة scale بإشارة سالبة: `ReflectX() = Scale(-1,1)`, `ReflectY() = Scale(1,-1)`, و`ReflectAboutHorizontalLine(y) = T(0,y)·ReflectY·T(0,−y)`. مستخدمة في: (1) `Ship.Draw`: لما السفينة تمشي لليسار الـ Y-scale بيتحول تدريجيًا إلى −1 عشان السطح يفضل ناحية فوق، (2) `Harbor.Draw`: اليابسة الجنوبية = انعكاس اليابسة الشمالية حوالين y=360، (3) `MenuScene`: انعكاس المنارة في الماء، والشعاع بيتقلب لما `cos(phase)` يبقى سالب.

## 7. DeltaTime
`LighthouseWindow.OnUpdateFrame` بياخد `args.Time` (ثواني بين الفريمات) ويعمله clamp لـ 0.05 ثانية (عشان أي توقف طويل ما يطيّرش السفن)، وبيمرره لكل `Update(dt)`. كل حركة = سرعة × dt، وكل animation = accumulator بيزيد بـ dt. التنعيم (smoothing) بالشكل `1 − exp(−k·dt)` فهو مستقل عن الـ FPS (`MathUtil.Smooth`). العنوان بيعرض الـ FPS للتجربة.

## 8. الشعاع: رسمه ودورانه
`LightBeam.Draw`: بنبني 3 مخاريط (fans) متداخلة بزوايا مختلفة، كل واحد: الرأس (المصباح) alpha عالي والحافة alpha=0، مع additive blending (`SrcAlpha, One`) فالضوء "يزوّد" سطوع اللي تحته. الدوران: `Lighthouse.Update` بيعمل `angle += angularVelocity * dt`. السرعة الأوتوماتيكية بتتحكم فيها Up/Down، والاتجاه Q، ولو ضغطت A/D التحكم اليدوي بيحل مكان الأوتوماتيك طول ما الزرار مضغوط.

## 9. كشف السفينة داخل الشعاع (`LightBeam.Contains`)
1. `v = shipPos − lampPos`, `d = |v|`. لو `d > Range + radius` ← خارج.
2. `cosθ = dot(beamDir, v/d)` ثم `θ = acos(cosθ)`.
3. السفينة مضاءة لو `θ ≤ HalfAngle + atan2(radius, d)` (بنضيف الحجم الزاوي للسفينة عشان تتحسب لو حافتها بس جوه المخروط).
المدى والزاوية بيتأثروا بالطقس (`RangeMultiplier`, `AngleMultiplier`) وبـ Shift (Focus).

التأثير على اللعب: `Ship.Update` — لو مضاءة `Guidance` بتزيد 1.1/ثانية، ولو لأ بتنقص (أسرع في الطقس السيئ). الاتجاه المطلوب = `LerpAngle(driftHeading, safeHeading, smoothstep(Guidance))`. السفينة اللي مش متنورة بتمشي ببطء ناحية صخرة (`DriftTarget`). تأثير بصري: حلقة نبض + وهج + شرر + قوس يبيّن قوة التوجيه.

المسار الآمن (`ComputeSafeHeading`): potential field — جذب ناحية مدخل الميناء ثم نقطة الرسو، وتنافر من كل صخرة والجزيرة (مع مركّبة جانبية عشان ما تعلقش).

## 10. كشف التصادم (`CollisionManager`)
- Circle–Circle: `dx²+dy² < (r1+r2)²` (من غير جذر تربيعي) ← السفينة ضد الصخور والجزيرة.
- Circle–AABB: نعمل clamp لمركز الدايرة جوه المستطيل ونقيس المسافة ← السفينة ضد اليابسة والأرصفة.
- Point-in-Polygon (ray casting even-odd) ← منطقة الرسو (`Harbor.DockZone`).
النتيجة `CollisionResult` بيتعامل معاها `GameManager` (غرق/رسو).

## 11. نظام الطقس (`WeatherSystem`)
State machine: Clear / Cloudy / Rain / Storm. مؤقت عشوائي 16–26 ثانية بيختار طقس جديد بأوزان تميل للعاصفة مع زيادة الـ level. القيم (سحب، مطر، رياح، مدى الشعاع...) بتتنعّم تدريجيًا ناحية البروفايل الجديد. التأثير على اللعب: يقصّر الشعاع ويضيّقه، يخلي السفن أخفت، رياح تزحزح السفن، وتسارع نسيان التوجيه. المطر: خطوط متحركة بميل حسب الرياح + دوائر تموّج على الماء. البرق: وميض + bolt (خطوط) ويكشف السفن لحظيًا. الطقس معروض في الـ HUD (أيقونة + اسم + نسبة الرؤية).

## 12. مسؤولية كل class
| Class | المسؤولية |
|---|---|
| `Program` | إعداد الـ context وتشغيل النافذة |
| `LighthouseWindow` | الحلقة الرئيسية، dt، الـ viewport |
| `GameManager` | الحالات (Menu/Playing/Paused/GameOver)، القواعد، السكور، الأرواح، الصعوبة |
| `InputManager` | الكيبورد → أفعال |
| `Camera` | Projection + letterbox |
| `Shader` / `Renderer2D` / `Transform2D` / `Col` | طبقة الرسم والرياضيات |
| `Lighthouse` / `LightBeam` | التحكم في الشعاع ورسمه وكشف السفن |
| `Ship` / `ShipSpawner` | سلوك السفن وتوليدها حسب المستوى |
| `Rock` / `Island` / `Ocean` / `Cloud` / `Harbor` | عناصر المشهد |
| `WeatherSystem` | الطقس والمطر والبرق |
| `CollisionManager` | اختبارات التصادم |
| `ParticleSystem` | شرر، حلقات، نصوص النقاط |
| `UIManager` / `VectorFont` / `MenuScene` | الواجهة، الخط المرسوم بالخطوط، خلفية القائمة |

## 13. الصعوبة والنقاط
كل 25 ثانية level جديد: عدد سفن أكبر (حتى 7)، فاصل توليد أقصر، سرعة أعلى (حتى ×1.9)، ناقلات ثقيلة، عواصف أكتر، وقت أقصر للسفن. النقاط: 100/180/260 حسب نوع السفينة × مكافأة وقت (حتى ×1.5)، و+250 كل 5 سفن. 3 أرواح؛ كل غرق أو انتهاء وقت = −1 روح، و0 = Game Over.
**تفسير شروط الخسارة:** الطلب ذكر "تصادم" و"انتهاء الوقت" و"فقد كل الأرواح" كشروط Game Over. نفّذتهم كالتالي: التصادم وانتهاء الوقت يخصمان روحًا، وGame Over لما تنتهي الأرواح. غيّر `GameManager.StartingLives` إلى 1 لو عايز أي حادث ينهي اللعبة فورًا.

## 14. أسئلة المدرّس المتوقعة (24)

1. **ليه OpenGL 3.3 Core وليه مش الـ immediate mode (`glBegin/glEnd`)؟** — الـ immediate mode deprecated؛ الـ Core بيجبرني على shaders وVBO، وده اللي بيشتغل على كل الأجهزة الحديثة وعلى macOS (مع `ForwardCompatible`).
2. **إيه الـ primitives اللي استخدمتها؟** — Points وLines وTriangles وTriangleFan (`PrimitiveType` في `Renderer2D.Flush`).
3. **إزاي رسمت دايرة؟** — Triangle Fan: مركز + n نقطة على المحيط `(cx + r·cosθ, cy + r·sinθ)`، آخر نقطة = الأولى (`Renderer2D.Ellipse`).
4. **الفرق بين Circle وEllipse؟** — الـ Ellipse بيستخدم `rx` و`ry` منفصلين، وممكن يتلف بزاوية. الـ Circle حالة خاصة `rx=ry`.
5. **إزاي رسمت polygon مقعّر؟** — Ear clipping في `FillPolygon`: ألاقي مثلث (ear) محدب ما فيهش نقاط تانية جواه، أرسمه وأشيل الرأس، وأكرر.
6. **يعني إيه vertex color وإزاي بيعمل gradient؟** — كل vertex ليه لون؛ الـ rasterizer بيعمل barycentric interpolation للـ `vColor` لكل fragment.
7. **ليه الـ shader صغير؟** — المشروع 2D فكل المطلوب: projection + لون. التحويلات بتتحسب على الـ CPU في `Transform2D` لأنها بتدمج الـ batching.
8. **اكتب مصفوفة الـ rotation والـ scale والـ reflection.** — Rotation: `[cos −sin; sin cos]`. Scale: `diag(sx, sy)`. Reflection: scale بـ −1 على محور (`ReflectX = diag(−1,1)`).
9. **ليه ترتيب الضرب مهم؟** — `T·R·S` بيطبّق S الأول ثم R ثم T. لو عكسنا الترتيب الجسم يلف حوالين نقطة الأصل بدل مركزه. شوف `Ship.Draw`.
10. **فين الـ reflection في الكود؟** — `Transform2D.ReflectX/ReflectY/ReflectAboutHorizontalLine`، واستخدامها في `Ship.Draw` و`Harbor.Draw` و`MenuScene`.
11. **إزاي الشعاع بيلف؟** — `angle += velocity·dt` ثم `Rotate(angle)` على المخروط المبني ناحية +X.
12. **إزاي بتعرف إن السفينة جوه الشعاع؟** — مسافة ≤ المدى، وزاوية بين اتجاه الشعاع واتجاه السفينة (dot product + acos) ≤ نص زاوية المخروط + الحجم الزاوي للسفينة.
13. **ليه استخدمت dot product مش atan2؟** — الاثنين صح؛ الـ dot يتجنب مشكلة الـ wrap حوالين ±π ويديني الزاوية بين متجهين مباشرة.
14. **يعني إيه DeltaTime وليه ضروري؟** — الزمن بين فريمين. بدونه السرعة تتوقف على الـ FPS. `position += v·dt` يخلي المسافة/الثانية ثابتة.
15. **ليه عملت clamp للـ dt؟** — لو الـ window اتجمّد أو اتسحب، الـ dt الكبير هيخلي السفن "تتنطط" وتعدّي من الصخور من غير تصادم.
16. **إزاي ضمنت إن التنعيم مستقل عن الـ FPS؟** — `1−exp(−k·dt)` بدل ثابت زي 0.1 كل فريم.
17. **إزاي اشتغل الـ collision؟** — Circle/Circle بالمسافة التربيعية، Circle/AABB بـ clamp، وPoint-in-Polygon (ray casting) للميناء.
18. **ليه دواير للسفن مع إن شكلها مستطيل؟** — تقريب سريع ودقيق كفاية (bounding circle). تحسينه: OBB أو عدة دواير على الهيكل.
19. **إزاي السفينة بتعرف تتفادى الصخور؟** — potential field: جذب للهدف وتنافر من العوائق + مركّبة مماسية. حدّ معروف: ممكن تعلق في minimum محلي نظريًا (الصخور موزعة عشان نقلل ده).
20. **إزاي الطقس بيأثر على اللعب؟** — المدى والزاوية (`BeamRangeMultiplier/AngleMultiplier`)، رؤية السفن، الرياح، سرعة نسيان التوجيه.
21. **إزاي بتعمل الـ transition بين الطقس؟** — أهداف (profiles) والقيم بتقترب منها بـ exponential smoothing.
22. **إزاي الـ blending شغال؟** — `SrcAlpha, OneMinusSrcAlpha` للعادي، و`SrcAlpha, One` (additive) للضوء والوهج (`Renderer2D.SetAdditive`).
23. **إزاي الـ batching بيشتغل وليه؟** — كل الـ vertices في array واحد وVBO واحد، ورسم واحد لكل نوع primitive متتالي؛ بيقلل عدد draw calls.
24. **ليه ما استخدمتش textures أو خط جاهز؟** — المطلوب procedural graphics. الخط عبارة عن `VectorFont`: strokes على شبكة 4×6 بتترسم بـ `ThickLine`.

## 15. حالة الاختبار
لم يتم تشغيل اللعبة في بيئة التطوير (ما فيهاش .NET SDK ولا إنترنت). ما اتأكد منه: مراجعة يدوية للكود فقط. **المتبقي عليك:** `dotnet run` وإرسال أي خطأ build/runtime لتصليحه، وبعدها هنكتب هنا جدول الاختبار الفعلي (startup, controls, detection, collisions, weather, score, pause, restart, game over).
