# ROOM3 Runtime Art

ROOM3 수신 원본을 용도별 영문 파일명으로 선별 복사한 Unity용 폴더입니다. 원본은 `ArtSource/Room3/Incoming/`에 그대로 보존합니다.

## 구조

- `Views/Overview`: 방 전체
- `Views/LeftWall`, `CenterWall`, `RightWall`: 벽별 기본/상태 화면
- `Views/CoffeeTable`: 소품이 놓인 커피테이블 화면
- `Views/LetterBoard`: `A → AL → ALB → ALBU → ALBUM` 보드 진행 화면
- `Views/Album`: 사진을 넣기 전/후 활동 앨범
- `Views/Locks`: 런타임 글자·방향·날짜를 얹을 빈 조작판
- `Layers/Interactables`: 액자, 쿠션, 잡지, 달력 장치 독립 레이어
- `Layers/Letters`: `L/B/U/M` 독립 레이어
- `Items`: 인벤토리용 합친 오래된 사진과 휴지 원본
- `Reference`: 정답/초기 글자가 박힌 참고 화면과 현재 Spec 위치에 맞지 않는 합성 화면. 런타임에 직접 연결하지 않습니다.

## 구현 전에 해결할 아트 차이

1. **문자 위치가 Spec과 다릅니다.**
   - ROOM3 Spec: `L=쿠션`, `B=잡지`, `U=액자`, `M=TV장`
   - 받은 합성 화면: `L=액자`, `B=TV장`, `U=쿠션`, `M=잡지`
   - 따라서 `Reference/ConflictingLetterLocations/`의 합성 화면은 런타임에 사용하지 않습니다. 독립 레이어를 잘라서 Spec 위치에 재배치하거나, 제품 결정을 통해 Spec을 바꿔야 합니다.
2. **방향 자물쇠가 5칸입니다.** Spec은 4칸 `→ ↓ ← ↑`입니다. 현재 빈 5칸 이미지는 임시 배경으로만 사용할 수 있습니다.
3. **앨범 이미지의 제목/날짜가 다릅니다.** 받은 이미지는 `2014 축제 준비위원회`, `2014.09.21`이고 Spec은 `2019 축제 준비위원회`입니다. 교체 또는 텍스트 보정이 필요합니다.
4. **휴지 PNG에 흰 배경이 있습니다.** 투명 누끼 처리가 필요하며, 처리 전 파일명에 `_raw_white_background`를 유지합니다.
5. **없는 최종 에셋:** 깨끗한 거울 상태, 학생 면담 통지서, 열린 출구 상태, 정확한 4칸 방향 자물쇠.
6. 일부 원본은 `1535×1024` 또는 `1535×1025`이고 대부분은 `1536×1024`입니다. 정렬/리사이즈는 화면 바인딩 전에 별도 확인합니다.

## 바인딩 원칙

- 상태의 원천은 Rules/Controller이며 Sprite는 표현만 담당합니다.
- `Reference/` 파일은 `Room3ImageLibrary`에 연결하지 않습니다.
- 빈 lock/calendar 이미지를 사용하고 실제 값은 런타임 UI로 표시합니다.
- 누락 또는 불일치 에셋은 잘못된 완성 이미지를 연결하지 말고 localized placeholder로 남깁니다.
