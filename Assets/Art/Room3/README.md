# ROOM3 Runtime Art

ROOM3 수신 원본을 용도별 영문 파일명으로 선별 복사한 Unity용 폴더입니다. 원본은 `ArtSource/Room3/Incoming/`에 로컬로 보존합니다.

## 구조

- `Views/Overview`: 방 전체
- `Views/LeftWall`: 기본 화면과 액자→`L`, 쿠션→`U` 상태
- `Views/CenterWall`: 캐비닛 기본/열림 상태
- `Views/RightWall`: 기본 화면과 TV장→`B` 상태 (`room3_right_wall_drawer_open.png`는 경로만 유지한 중앙 벽 서랍 상태 원본)
- `Views/CoffeeTable`: 잡지·각티슈가 없는 기본 화면과 잡지→`M` 상태
- `Views/LetterBoard`: `A → AL → ALB → ALBU → ALBUM` 진행 화면
- `Views/Album`: 사진을 넣기 전/후 `2014 축제 준비위원회` 활동 앨범
- `Views/Locks`: 런타임 글자·방향·날짜를 얹을 빈 조작판
- `Layers/Interactables`: 액자, 쿠션, 잡지, 달력 장치 독립 레이어
- `Layers/Letters`: `L/B/U/M` 독립 레이어
- `Layers/CoffeeTable`: 커피테이블 위 `AL → ALB → ALBU → ALBUM` 퍼즐판 진행 누끼
- `Items`: 합친 오래된 사진과 투명 배경 각티슈
- `Reference/PrefilledControls`: 값이 박힌 참고 화면. 런타임에 직접 연결하지 않습니다.

## 승인된 에셋 기준

- 문자 위치: `L=액자`, `B=TV장`, `U=쿠션`, `M=잡지`
- 방향 자물쇠: 5칸, 왼쪽부터 `↑ ↓ ← ↓ →`
- 활동 앨범: `2014 축제 준비위원회`, 페이지 날짜 `2014.09.21`
- 보드 배치 순서와 캐비닛 암호는 계속 `L → B → U → M`, `ALBUM`입니다.
- 달력 출구 정답은 면담 통지서의 실제 면담일 `2019/05/20`이며 앨범 연도와 별개입니다.

## 임시 렌더링 후 요청할 에셋

기능 구현을 막지 않고 먼저 localized placeholder 또는 단순 생성 UI로 표현합니다. 플레이 경로가 완성된 뒤 다음 최종 에셋을 한 번에 요청합니다.

- 학생 면담 통지서
- 열린 출구 상태
- 플레이 QA에서 추가로 확인된 rough-rendered 상태/피드백

`Items/room3_tissue_box.png`와 `Views/Mirror/room3_mirror_clean_face.png`는 `ArtSource/Room3/Incoming/3번방`의 승인 원본에서 가져와 런타임에 직접 연결합니다.

## 바인딩 원칙

- 상태의 원천은 Rules/Controller이며 Sprite는 표현만 담당합니다.
- 빈 lock/calendar 이미지를 사용하고 실제 값은 런타임 UI로 표시합니다.
- 커피테이블 보드 진행 누끼는 `1536×1024` 전체 프레임을 그대로 겹치며 별도 재크롭하지 않습니다.
- `Reference/PrefilledControls`는 초기 상태나 정답 상태로 바인딩하지 않습니다.
- 일부 원본의 `1535×1024`, `1535×1025` 크기는 화면 바인딩 시 동일 프레임에 맞추되 원본 파일 자체는 변형하지 않습니다.
- 누락되거나 부적합한 에셋은 잘못된 이미지를 대신 연결하지 않고 객체 범위 안에 localized placeholder를 렌더링합니다.
