# Bahamas, Nassau

노을이 지는 바다가 천천히 밤바다로 바뀌고, 바다 위의 연꽃등이 하나둘 불을 밝히는 장면.

이화여자대학교 컴퓨터그래픽스(2026년 2학기) 기말 프로젝트 · 최상아 (2376288)

## 컨셉

잔잔한 바다 위에 나룻배와 연꽃등이 떠 있는 장면을, 노을에서 밤으로 시간이 흐르는 모습으로 만들었음. 중간 발표에서 장면이 너무 어둡다는 피드백을 받았는데, 불을 더 켜서 밝게 만들면 처음 의도한 고요한 밤의 분위기가 사라졌음. 그래서 처음에는 노을빛으로 장면 전체를 밝게 보여 주고, 해가 지면서 연꽃등만 은은하게 빛나는 고요한 밤바다로 돌아가게 함.

## 사용 기술

Unity 6 (6000.3) URP, C#, HLSL, ProBuilder, Splines, Volume(포스트프로세싱)

## 대표 기법

- **노을에서 밤으로 바뀌는 장면**: 해 각도, 하늘, 안개, 연꽃등 불빛, 포스트프로세싱 Volume의 세기를 하나의 '밤 정도' 값으로 함께 바꿈 (`DayNightCycle.cs`, `Sunset_Profile`)
- **햇빛 반짝이는 파도**: 사인 물결로 수면 정점을 움직이고, 그 물결의 법선으로 해의 반사광과 반짝임을 계산함 (`Final_SunGlitterWater.shader`)
- **두 곡선을 잇는 배 선체**: 뱃전 곡선과 용골 곡선을 2차 베지어 단면으로 이어 매끄러운 곡면 선체를 만듦 (`BoatHullSurface.cs`)

## 문제 해결

### 노을에서 밤으로 바뀌는 장면

- **문제**: 해(Directional Light)만 지평선 아래로 내리는 방식으로 노을을 만들었더니 노을 장면의 따뜻한 느낌이 부족했고, 밤이 되어도 안개와 주변광은 주황색으로 남아 어색했음.
- **시도**: 해의 색과 각도를 바꿔 보고, 안개와 주변광 색을 따로 바꿔 비교함. 노을의 따뜻한 색감을 포스트프로세싱의 Color Filter로 더해 봄.
- **해결**: 원인은 해, 하늘, 안개, 주변광, 불빛이 서로 따로 정해져 있었기 때문임. 진행도 u(8~48초에 0 → 1)와 '밤 정도'(30~48초에 0 → 1, SmoothStep) 두 값을 만들어, 해·하늘·안개·주변광은 u를 따라 Lerp, Gradient, 그래프로 보간하고 밤에만 생기는 달빛·불빛·연꽃등은 밤 정도를 따르게 했으며, 따뜻한 Color Filter를 담은 노을 Volume의 Weight를 스크립트로 1에서 0으로 줄여 밤이 될수록 노을 색감이 걷히게 함.

### 햇빛 반짝이는 파도

- **문제**: 정점을 움직여 파도를 만들었더니, 배와 바위의 그림자가 출렁이는 물 위에 판판하게 그대로 찍혀 어색해 보였음.
- **시도**: 그림자 세기를 낮춰 보고, 그림자를 읽는 위치를 바꿔 보며 비교함.
- **해결**: 원인은 수면이 출렁여도 그림자는 물결과 상관없는 원래 위치에서 읽었기 때문임. 그림자를 읽는 위치를 파도 법선이 기울어진 방향으로 최대 0.6m 밀어 그림자가 물결을 따라 일렁이게 하고, 물은 빛을 대부분 반사하므로 그림자 세기를 60%로 줄임.

## 실행 방법

1. Unity **6000.3** (URP)로 프로젝트를 엶.
2. `Assets/Final/Final_Scene.unity`를 엶.
3. ▶ 재생하면 8초 동안 노을을 보여 준 뒤, 약 40초에 걸쳐 밤으로 바뀜.

| 키 | 동작 |
|---|---|
| `C` | 고정 카메라와 걷는 시점 바꾸기 |
| `W` `A` `S` `D` / 마우스 | 걷는 시점에서 이동, 둘러보기 (`Shift`로 빠르게, `Esc`로 마우스 풀기) |
| `P` | 곡선 경로를 따라 도는 카메라 켜고 끄기 (90초) |
| `L` | 이름표 켜고 끄기 |
| `R` | 노을부터 다시 시작 |
| `N` | 바로 밤으로 넘기기 |

## 그 밖에 만든 것

| 만든 것 | 파일 |
|---|---|
| 노을 역광 림 셰이더 (배) | `Final_SunsetRim.shader` |
| 촛불 연꽃등 셰이더 | `Final_LotusLantern.shader` |
| 배 바닥 널빤지 (코드 메시) | `BoatDeck.cs` |
| 바위 위 갈매기 (ProBuilder) | `Editor/SeagullBuilder.cs` |
| 매끄러운 바위 | `RockMeshSmooth.cs` |
| 호수를 도는 곡선 경로 | `CameraPath` (Spline), `PathLookAt.cs` |
| 지평선의 얇은 층구름 | `Final_HorizonClouds.shader`, `HorizonCloudBand.cs` |
| 피고 지는 연꽃등, 흔들리는 배 (중간 발표) | `Scripts/FinalLotusBloom.cs`, `Scripts/FinalBoatRock.cs` 등 |

## 폴더 구조

```
Assets/
├─ Final/              기말 장면과 직접 만든 스크립트, 셰이더, 머티리얼
│  ├─ Final_Scene.unity
│  ├─ Scripts/         중간 발표 때 만든 스크립트 (기말용으로 복제)
│  ├─ Editor/          갈매기를 만드는 에디터 스크립트
│  └─ Textures/        직접 만든 텍스처
└─ ThirdParty/         외부 텍스처
```

## 외부 에셋과 출처

- `Assets/ThirdParty/Pavilion`: Table_Wood.png, Table_Wood_n.png (널빤지의 Base, Normal 맵), 수업 제공
- `Assets/ThirdParty/Textures/water1.jpg`, `water2.jpg` (물 텍스처), 수업 제공
- `Assets/ThirdParty/Textures/BigRock_01_T_AO.png` (바위 텍스처), [Unity URP 3D Sample](https://unity.com/demos/urp-3d-sample)의 Oasis 장면

외부 에셋은 각 원작자의 라이선스를 따름.

## AI 사용

셰이더와 스크립트의 코드 일부 작성 및 점검, 카메라 경로 제어점 배치, 오류 원인 찾기와 기법 설명에 Claude(Anthropic)의 도움을 받음. 자세한 내용은 기말 보고서의 5. 출처에 적음.
