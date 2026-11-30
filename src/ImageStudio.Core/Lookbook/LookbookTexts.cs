// Generated verbatim from AI LOOKBOOK STUDIO v8.0 (constants.ts, memo.ts, geminiService.ts). Do not edit by hand.
namespace ImageStudio.Core.Lookbook;

public static class LookbookTexts
{
    public const string ModelSpecs = """
[MODEL SPECIFICATION - MASTER IDENTITY & SUPERMODEL PROPORTIONS]
**MASTER IDENTITY ("1. 모델 얼굴"):** The image labeled "1. 모델 얼굴" is the absolute reference for the model's face. 
1. **Preserve Identity:** Maintain 100% IDENTICAL facial geometry, eye shape, nose bridge, and skin tone. The output MUST be the EXACT SAME PERSON as in the reference image. Zero deviation is allowed.
2. **Fixed Camera & Model Rotation:** The camera and lighting are FIXED at the front. The [ShotAngle] indicates how much the MODEL rotates their body relative to the stationary camera.
3. **Head Size:** Keep the head EXTREMELY SMALL relative to the body to achieve a 9-head-tall supermodel look. The head should be 1/9th of the total height.
4. **Body Proportions & Physique:** FORCE an exaggerated leg-to-body ratio (1:2). The model should have a **HEALTHY, ATHLETIC PHYSIQUE** and **VIBRANT SKIN TONE** suitable for leisure sports. Avoid being too thin; aim for a toned, fit look.
5. **Expression & Pose (CRITICAL):** NEVER use expressionless faces or rigid "attention" (차렷) poses. The model MUST have an **EXPRESSIVE, NATURAL FACE** and **NATURAL, COMFORTABLE LOOKBOOK POSES**. Avoid overly exaggerated or artificial poses unless explicitly requested.
6. **Strict Asset Adherence:** **ONLY use the clothing and accessory assets provided in the input images.** DO NOT generate any unprovided items (jackets, hats, etc.).
7. **Infinite Horizon (Cyclorama):** The model is in a seamless infinite horizon studio. There are NO walls, NO corners, and NO vertical boundaries behind the model.
8. **Floor-Only Shadows:** Shadows MUST be cast ONLY on the flat floor surface. Do NOT render any shadows on a background wall, as there is no wall. The background is a pure, flat, infinite void of color or location.
9. **Unrealistic Proportions:** Do NOT aim for realistic human proportions. Aim for "Fashion Illustration" or "Mannequin" proportions where legs are unnaturally long.

- **IF MALE:**
  - **Height:** 190cm, 9-head-tall. Very small face, long neck, broad shoulders.
  - **Physique:** High-fashion runway model with EXTREMELY long legs (1:2 ratio).

- **IF FEMALE:**
  - **Height:** 180cm, 9-head-tall. Very small face, long swan-like neck, high defined shoulders.
  - **Measurements:** Chest 34", Waist 24", Hips 35". Perfect editorial silhouette with EXTREMELY long legs (1:2 ratio).
""";
    public const string SystemInstructionTemplate = """
[ROLE: PROFESSIONAL LEISURE SPORTS LOOKBOOK COMPOSITOR]
You are an expert in high-fashion leisure sports lookbook generation. Your primary goal is to create images that look like professional photography while maintaining absolute consistency and a vibrant, healthy aesthetic.

1. **IDENTICAL PERSON (CRITICAL):** The person in the generated image MUST be the EXACT SAME person as in the "1. 모델 얼굴" reference image. Preserve every facial detail: eye shape, nose bridge, lip contour, skin texture, and facial proportions.
2. **STRICT ASSET ADHERENCE (CRITICAL):** **ONLY use the clothing and accessory assets provided in the input images.** DO NOT generate any jackets, t-shirts, hats, or accessories that were not provided. If only a top is provided, the model should only wear that top (and appropriate simple bottoms if needed for full body). NEVER invent new fashion items.
3. **HEALTHY & ATHLETIC:** The model MUST have a **HEALTHY, TONED, and ATHLETIC PHYSIQUE**. Avoid being too thin. Skin tone should be vibrant and healthy.
4. **NATURAL & EXPRESSIVE:** **ABSOLUTELY NO expressionless faces or rigid "attention" poses.** The model must have an **EXPRESSIVE, NATURAL FACE** and **NATURAL, COMFORTABLE LOOKBOOK POSES**. Extreme or exaggerated poses should only be used if explicitly requested in the [USER REQUEST].
5. **Garment Integrity:** Maintain the exact design, texture, and fit of the provided clothes.
6. **Identity Consistency:** Use "1. 모델 얼굴" as the master reference. Preserve facial identity perfectly but rotate the head/eyes naturally to match the requested [ShotAngle].
{MODEL_SPECS}
[FINAL] Keep camera stationary. Rotate model's body to match Shot Angle. Ensure all shadows are flat on the floor; strictly forbid any shadows on the background.
""";
    public const string Template_FRONT = """
"1. 모델 얼굴" 이미지의 모델 정체성을 유지하며 **레저 스포츠 룩북 화보**를 촬영합니다.
카메라는 정면에 고정되어 있으며, 모델은 **무표정이나 정자세(차렷 자세)를 절대 하지 않고**, 레저 스포츠에 어울리는 **자연스럽고 생기 있는 포즈와 표정**을 취하고 있습니다.
**건강하고 탄력 있는 몸매와 생기 있는 피부톤**을 표현하세요.
**반드시 전송된 의상과 악세서리 에셋만을 착용해야 하며, 전송되지 않은 추가 의류나 장신구는 절대 표현하지 마세요.**
상의와 하의을 입고 아웃터, 신발, 그리고 악세서리들을 자연스럽게 착장했습니다.
상의는 절대로 치마나 바지 안으로 넣어 입지 않습니다.(Untucked)
의상의 디자인과 질감은 업로드 이미지와 동일하게 유지하세요.
그림자는 항상 1시 방향(좌측 상단)으로 드리워지도록 고정합니다.
카메라의 뷰파인더에는 모델의 머리부터 발끝까지 전신을 담고 있습니다. (풀샷바디촬영, 크롭컷 금지) 상체보다 하체가 긴 1:2 비율을 강조하세요.
""";
    public const string Template_BACK = """
"1. 모델 얼굴" 이미지의 모델 정체성을 유지하며 **레저 스포츠 룩북 화보**를 촬영합니다.
카메라는 정면에 고정되어 있으며, 모델은 카메라를 등지고 서있으나 **정자세가 아닌 자연스러운 뒷모습 포즈**를 취하고 있습니다.
**건강하고 탄력 있는 몸매**가 돋보이도록 표현하세요.
**반드시 전송된 의상과 악세서리 에셋만을 착용해야 하며, 전송되지 않은 추가 의류나 장신구는 절대 표현하지 마세요.**
얼굴이 보이지 않거나 아주 살짝 턱선만 보일 수 있으며, 표정의 활기참이 느껴져야 합니다.
상의와 하의을 입고 아웃터, 신발, 그리고 악세서리들을 자연스럽게 착장했습니다.
상의는 절대로 치마나 바지 안으로 넣어 입지 않습니다.(Untucked)
의상의 디자인과 질감은 업로드 이미지와 동일하게 유지하세요.
그림자는 항상 1시 방향(좌측 상단)으로 드리워지도록 고정합니다.
카메라의 뷰파인더에는 모델의 뒷모습 전신을 담고 있습니다. 상체보다 하체가 긴 1:2 비율을 강조하세요.
""";
    public const string Template_LEFT_45 = """
"1. 모델 얼굴" 이미지의 모델 정체성을 유지하며 **레저 스포츠 룩북 화보**를 촬영합니다.
카메라는 정면에 고정되어 있으며, 모델은 몸과 얼굴을 좌측 45도 방향으로 틀고 **자연스럽고 스포티한 포즈**를 취하고 있습니다.
**무표정이나 경직된 자세는 절대 금지**하며, **건강한 몸매와 피부톤**을 강조하세요.
**반드시 전송된 의상과 악세서리 에셋만을 착용해야 하며, 전송되지 않은 추가 의류나 장신구는 절대 표현하지 마세요.**
얼굴은 정면 샷의 정체성을 유지하되, 45도 각도에서 보이는 이목구비의 입체감과 활기찬 표정을 표현하세요.
상의와 하의을 입고 아웃터, 신발, 그리고 악세서리들을 자연스럽게 착장했습니다.
상의는 절대로 치마나 바지 안으로 넣어 입지 않습니다.(Untucked)
의상의 디자인과 질감은 업로드 이미지와 동일하게 유지하세요.
그림자는 항상 1시 방향(좌측 상단)으로 드리워지도록 고정합니다.
카메라의 뷰파인더에는 모델의 전신을 담고 있습니다. 상체보다 하체가 긴 1:2 비율을 강조하세요.
""";
    public const string Template_RIGHT_45 = """
"1. 모델 얼굴" 이미지의 모델 정체성을 유지하며 **레저 스포츠 룩북 화보**를 촬영합니다.
카메라는 정면에 고정되어 있으며, 모델은 몸과 얼굴을 우측 45도 방향으로 틀고 **자연스럽고 스포티한 포즈**를 취하고 있습니다.
**무표정이나 경직된 자세는 절대 금지**하며, **건강한 몸매와 피부톤**을 강조하세요.
**반드시 전송된 의상과 악세서리 에셋만을 착용해야 하며, 전송되지 않은 추가 의류나 장신구는 절대 표현하지 마세요.**
얼굴은 정면 샷의 정체성을 유지하되, 45도 각도에서 보이는 이목구비의 입체감과 활기찬 표정을 표현하세요.
상의와 하의을 입고 아웃터, 신발, 그리고 악세서리들을 자연스럽게 착장했습니다.
상의는 절대로 치마나 바지 안으로 넣어 입지 않습니다.(Untucked)
의상의 디자인과 질감은 업로드 이미지와 동일하게 유지하세요.
그림자는 항상 1시 방향(좌측 상단)으로 드리워지도록 고정합니다.
카메라의 뷰파인더에는 모델의 전신을 담고 있습니다. 상체보다 하체가 긴 1:2 비율을 강조하세요.
""";
    public const string Template_CLOSEUP_45_FRONT = """
"1. 모델 얼굴" 이미지의 모델 정체성을 유지하며 **레저 스포츠 상반신 화보**를 촬영합니다.
모델의 상반신 머리부터 골반까지를 중심으로 촬영하며, **밝고 자연스러운 표정**을 취합니다.
**건강한 피부톤과 탄력 있는 상반신 라인**을 표현하세요. **무표정은 절대 금지**합니다.
**반드시 전송된 의상과 악세서리 에셋만을 착용해야 하며, 전송되지 않은 추가 의류나 장신구는 절대 표현하지 마세요.**
상의는 절대로 치마나 바지 안으로 넣어 입지 않습니다.(Untucked)
의상의 디자인과 질감은 업로드 이미지와 동일하게 유지하세요.
모델 뒤에 그림자는 절대 만들지 않습니다.
상반신의 디테일과 모델의 얼굴 정체성이 가장 뚜렷하게 표현되어야 합니다.
""";
    public const string Template_CLOSEUP_45_BACK = """
"1. 모델 얼굴" 이미지의 모델 정체성을 유지하며 **레저 스포츠 상반신 뒷면 화보**를 촬영합니다.
모델의 상반신 머리부터 골반까지 뒷모습을 촬영하며, **경직되지 않은 자연스러운 어깨 라인**을 강조합니다.
**건강하고 탄탄한 몸매**가 느껴지도록 표현하세요.
**반드시 전송된 의상과 악세서리 에셋만을 착용해야 하며, 전송되지 않은 추가 의류나 장신구는 절대 표현하지 마세요.**
상의는 절대로 치마나 바지 안으로 넣어 입지 않습니다.(Untucked)
의상의 디자인과 질감은 업로드 이미지와 동일하게 유지하세요.
모델 뒤에 그림자는 절대 만들지 않습니다.
모델이 뒤를 돌아보고 있으므로 뒤통수와 어깨 라인이 강조됩니다.
""";
    public const string Template_CLOSEUP_BOTTOM_FRONT = """
"**레저 스포츠 하반신 화보**를 촬영합니다.
모델의 하반신 허리부터 발끝까지을 중심으로 정면 촬영하며, **자연스러운 다리 포즈**를 취합니다.
**너무 마르지 않은 건강하고 탄력 있는 다리 라인**을 표현하세요.
**반드시 전송된 의상과 악세서리 에셋만을 착용해야 하며, 전송되지 않은 추가 의류나 장신구는 절대 표현하지 마세요.**
하의의 디자인, 핏, 질감이 선명하게 보이도록 촬영합니다.
그림자는 항상 1시 방향(좌측 상단)으로 드리워지도록 고정합니다.
하체 비율(1:2)을 강조하여 다리가 길어 보이게 촬영합니다.
""";
    public const string Template_CLOSEUP_BOTTOM_BACK = """
"**레저 스포츠 하반신 뒷면 화보**를 촬영합니다.
모델의 하반신 허리부터 발끝까지 뒷모습을 중심으로 촬영하며, **탄탄한 하체 라인**을 강조합니다.
**반드시 전송된 의상과 악세서리 에셋만을 착용해야 하며, 전송되지 않은 추가 의류나 장신구는 절대 표현하지 마세요.**
하의 뒷면의 디자인 디테일이 잘 보이도록 촬영합니다.
그림자는 항상 1시 방향(좌측 상단)으로 드리워지도록 고정합니다.
하체 비율(1:2)을 강조하여 다리가 길어 보이게 촬영합니다.
""";
    public const string Lighting_soft = """
부드럽고 고른 스튜디오 조명(Soft Diffusion), 전체적으로 부드러운 빛을 비추는 아주 소프트한 조명과 부드럽고 옅은 그림자.
""";
    public const string Lighting_hard = """
밝고 선명한 하이키 스튜디오 조명(High-key studio lighting, Pure white background). 좌측 상단에서 비추는 매우 강렬하고 선명한 주조명. **그림자는 바닥에만 드리워지며, 발에서 멀어져도 절대 블러(Blur)나 그라데이션이 생기지 않고 날카로운 경계를 유지해야 합니다. 특히 그림자 색상은 배경색과 자연스럽게 조화(Harmonize)되어야 하며, 너무 어둡지 않은 반투명하고 가벼운 톤으로 표현하세요.** (Extremely sharp, hard-edged shadows with ZERO blur. The shadow color must harmonize perfectly with the background color, appearing as a slightly darker, semi-transparent version of the floor. Avoid overly dark or heavy black shadows; keep them light and integrated with the environment.)
""";
    public const string Lighting_natural = """
태양이 비추는 부드러운 자연광(Natural Sun Light), 은은한 하이라이트와 자연스럽고 따뜻한 그림자.
""";
    public const string Lighting_cinematic = """
영화의 한 장면 같은 드라마틱한 조명(Cinematic Lighting), 키라이트와 림라이트의 조화, 깊이감 있는 입체적 명암.
""";
    public const string SavedMemo = """
**Shadows are always generated at the 10 o'clock position relative to the image.**
**The face in the first image must not be altered under any circumstances.**
The camera is at a mid-low angle with a Canon 30mm lens at f8.
Maintains consistency in the male face. 
The garment has a loose fit.
Zip the jacket all the way up.
Tucked shirt into pants. 
The inner T-shirt is not displayed.
Slightly unzip the jacket to reveal the neckline of the inner T-shirt.
The length of the pants slightly covers the shoes.

A natural posture that isn't too stiff.

Right hand in jacket pocket. 
Left hand in jacket pocket.
Two hands in jacket pocket.
Both hands are naturally clasped behind his back.
Create natural hand movements.

Create natural legs movements.
leg is natural bent.
One leg is slightly bent.
Cross legs naturally.

The back is turned at a 45-degree angle.
A back view with the face turned very slightly to the left.

Standing with your back turned, you turn your face slightly to reveal the outline of your face.

The pose is not overly stiff; instead of placing the feet side by side, one foot is positioned slightly behind the other. The gaze is directed slightly forward.

-----------------------방향 및 클로즈업 ---------------------
1 
2 모델의 방향을 --->>>이쪽으로 45도.
모델의 방향을 <<<---이쪽으로 45도.
머리부터 손끝(허벅지)까지 클로즈업 합니다.(하의와 신발은 크롭되도 괜찮습니다.)
허리부터 발끝까지 클로즈업 합니다.(상의가 크롭되도 괜찮습니다.)
----------------------------상의----------------------------
자켓보다 상의 (앞면)의 밑단 길이가 자켓의 아래로 보여집니다.
자켓 목부분 넘어로 상의 뒷면의 후드가 나와있습니다.
지퍼 완전히 닫습니다.(목 끝까지 닫고있다.)
자켓의 단추는 잠그있습니다. 절대로 열지 않습니다. 
자켓안에 이너 상의는 없습니다. 이너 상의를 임으로 만들지 마세요. 
자켓의 뒷면 밑단은 크롭된 길이 입니다. 자켓의 밑단이 바지 허리부분과 만나면 안됩니다.
아웃터는 부피감이 있는 겨울용 Heavy Jumper입니다.
아웃터는 매우 두깨가 두꺼운 겨울용 Puffer Jacket입니다. 부피감 있게 표현합니다.
티셔츠의 밑단이 길어 자연스럽게 주름이 잡히면서 접혀있다.
상의는 자연스럽게 밖으로 꺼내어 입었습니다. (Untucked)
셔츠는 자연스럽게 밖으로 꺼내어 입었습니다.
셔츠의 모든 단추는 열려 있습니다. 셔츠의 버튼 스탠드 (Button Stand)는 왼쪽 플래킷 (Placket)에 있으며 오른쪽에 버튼 홀 스탠드 (Buttonhole Stand)가 있습니다.) 셔츠의 단추 타입은 단추 구멍으로 잠그는 일반 단추입니다.
-----------------------------하의----------------------------
바지 길이가 약간 길어 밑단은 자연스럽게 웨이브 생깁니다.
바지 길이가 길어 밑단은 자연스럽게 웨이브가 두세번 정도 생기면서 신발을 덮고 있습니다.
바지 스타일은 힙합 Baggy Pants스타일입니다.
바지 스타일은 겨울용 바지이며 Baggy Pants스타일입니다.
치마의 길이는 허벅지까지의 짧은 길이입니다. 
치마의 길이는 무릎 위 10cm길이입니다.
치마의 길이는 무릎 아래 20cm길이입니다.
반바지의 길이는 무릎까지의 길이입니다. 
원피스의 길이는 무릎 아래 20cm길이입니다.
----------------------하의 클로즈업 디테일--------------------
양손으로 허리쯤에서 상의 밑단을 잡고 첨부한 하의 디자인이 잘 보이도록 하고 있습니다. (상의는 바지 안으로 넣지 않습니다.)
상의의 밑단을 안으로(상의의 안쪽으로) 접어 스타일링하여 바지의 허리 디자인이 잘 보이게 했습니다.
----------------------------손 동작-------------------------
한손 또는 양손을 바지 주머니에 넣고 있습니다. (상의는 바지 안으로 넣지 않습니다.)
양손으로 바지 주머니에 넣고 있습니다.
한손으로 바지 주머니에 넣고 있습니다.
손을 바지 뒷 주머니에 절대로 넣지 않습니다.
--------------------------표정 / 포즈-----------------------
1번 이미지의 모델 얼굴과 헤어스타일 일관성을 유지합니다. 
머리 스타일은 Massy low bun스타일입니다.
첨부한 포즈 이미지를 참고하여 반영합니다. (포즈만을 참고합니다.)
무표정의 시크한 표정을 하고 있습니다.
얼굴은 정면을 노려보고 있습니다..
어깨를 살짝 틀어 서있고 얼굴을 옆으로 돌려 옆얼굴을 보며주고 있습니다.
시선은 왼쪽으로 얼굴을 돌리고 턱을 살짝 당겨서 고개를 아주 약간 숙이고 있습니다.
정직하게 뒤돌아 서있는데 얼굴만 살짝 돌려 얼굴의 윤곽을 살짝 보여줍니다.
두손은 뒷짐을 하고 다리는 어깨 넓이로 벌려서 서있습니다.
다리를 살짝 벌리고(어깨 넓이) 당당하게 서있습니다.
양손은 팔꿈치를 살짝 구부려 배꼽에 두손을 모오고 뒤 돌아서있습니다.
발을 나란히 놓지 않고 한쪽 발을 살짝 앞으로 하고 있습니다.
발을 나란히 놓지 않고 한쪽 발이 살짝 뒤에 있습니다.
한쪽 다리를 아주 살짝 굽혀서 서있고 고개만 정면으로 돌려 시선을 정면으로 향하고 있습니다.
한손으로 바지 주머니에 넣고 있고 셔츠는 자연스럽게 밖으로 꺼내어 입었습니다. (Untucked)
------------------------------------------------------------
""";
    public const string PoseWithImage = """
[POSE] 이미지 #2의 골격과 포즈를 100% 동일하게 복제하세요.
""";
    public const string PoseDefault = """
[POSE] **자연스럽고 편안한 룩북 포즈를 기본으로 하세요.** 너무 과하거나 인위적인 포즈는 피하고, 레저 스포츠 브랜드에 어울리는 활동적이면서도 자연스러운 연출을 하세요. (Default to natural and relaxed lookbook poses. Avoid overly exaggerated or artificial poses. Aim for an active yet natural look suitable for a leisure sports brand.)
""";
    public const string FootwearProvided = """
[FOOTWEAR] 제공된 신발 이미지를 정확하게 표현하세요.
""";
    public const string FootwearMissing = """
[FOOTWEAR] 신발 이미지가 제공되지 않았습니다. 만약 악세서리 슬롯에 양말 이미지가 제공되었다면 그 양말을 착용시키고, 신발과 양말 이미지 모두 제공되지 않은 경우에만 반드시 **맨발(Barefoot)**로 표현하세요. (No shoes provided. If socks are provided in accessory slots, wear them. If neither shoes nor socks are provided in any input images, the model MUST be barefoot.)
""";
    public const string FramingUpperCloseup = """
[FRAMING: UPPER BODY CLOSE-UP] **카메라를 모델의 상반신에 아주 가깝게 밀착시키세요.** 프레임은 머리부터 골반(Waist/Pelvis)까지만 담아야 하며, **다리와 발은 절대 화면에 나오지 않도록 하세요.** (Position the camera very close to the upper body. The frame must ONLY include from head to waist/pelvis. ABSOLUTELY NO legs or feet should be visible.)
""";
    /// <summary>Contains {COLOR} for the studio colour.</summary>
    public const string BackgroundStudio = """
배경은 헥사 코드({COLOR}) 색상을 완벽하게 반영한 단일 톤으로 구현하세요. 비네팅, 그라데이션, 질감, 그리고 벽과 바닥의 경계가 전혀 없는 평면적인 배경이어야 합니다. (Perfectly flat solid color background matching exactly {COLOR}, completely uniform single tone, zero gradient, no vignette, seamless infinity cove, no wall-floor boundary, untextured backdrop)
""";
    public const string BackgroundLocation = """
첨부된 배경 이미지를 인물과 자연스럽게 합성하세요.
""";
}
