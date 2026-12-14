# 상품 관리 학습 노트 (5·6차시)

| 차시 | 주제 |
|---|---|
| [5차시](#5차시-상품-관리-mvvm-목록-상세-crud) | MVVM 목록-상세 CRUD (SQLite, 편집용 사본, 실행 조건, 검증) |
| [6차시](#6차시-di-컨테이너-microsoftextensionsdependencyinjection) | DI 컨테이너 (등록, 생명 주기, IDialogService, 닫기 확인) |

---

# 5차시. 상품 관리 (MVVM 목록-상세 CRUD)

Delphi 개발자의 WPF 학습 노트. 1~4차시(레이아웃, 바인딩, Command, 목록)는 `Exam_Xaml/WpfApp1/README.md`에 있다.

**목표**: 새 프로젝트를 MVVM 폴더 구조로 처음부터 만든다. 왼쪽 목록에서 고르고 오른쪽에서 편집·저장하는 화면을 **SQLite DB**와 연결하고, 편집용 사본·실행 조건·검증까지 실무 형태로 갖춘다.

![목표 화면](docs/00-sample.png)

## 실습 단계

| 단계 | 한 일 | 관찰한 것 / 핵심 |
|---|---|---|
| 1 | 폴더 구조, Model, DB 준비, Repository, 목록 조회, `App` 조립 | VM은 Repository를 **생성자로 받음**. 조립은 `App.OnStartup` 한 곳 |
| 2 | 검색어 + 분류 조건 | "전체"·빈 검색어 → `null` 변환은 **VM 몫** |
| 3 | 상세 폼: 편집용 **사본**, 수정됨, 취소 | 폼을 고쳐도 목록은 그대로. 취소 = 사본 다시 만들기 |
| 4 | 저장(Update) / 신규(Insert) | 저장 대상은 원본이 아니라 사본(`ToProduct()`). 목록은 행 **바꿔 끼우기** |
| 5 | 삭제, 버튼 실행 조건 표, `IsBusy` | 벨은 Command마다 따로. 작업 중엔 목록·폼 잠금 |
| 6 | 검증 (`ObservableValidator`) | 형변환 실패는 VM이 모름 → 사본을 `string`으로. 중복 코드는 DB가 판단 |

## 핵심 세 줄

- **화면이 늘면 VM이 늘고, 테이블이 늘면 Repository가 는다.** 의존은 View → VM → Repository → Model 한 방향.
- 편집은 **사본**에서 한다. 저장할 때만 원본(DB, 목록)에 반영하므로 취소가 쉽고 목록이 미리 바뀌지 않는다.
- "이 값이 바뀌면 할 일"은 그 값의 `On...Changed`에, "다시 읽어/다시 물어봐"는 `NotifyPropertyChangedFor` / `NotifyCanExecuteChangedFor`에.

---

## 5.1 구조와 조립

![구조와 조립 순서](docs/01-structure.png)

```
ProductManager/
├ Models/       Product              데이터 한 건. 아무것도 모름 (알림 없음)
├ Data/         IProductRepository   DB 접근 약속
│               ProductRepository    Dapper + SQLite 구현
│               DbInitializer        테이블 생성, 비어 있으면 샘플
├ ViewModels/   MainViewModel        화면 상태와 동작
│               ProductForm          편집용 사본 (알림 + 검증)
├ Views/        MainWindow.xaml      VM 속성 이름만 앎
└ App.xaml.cs                        조립 (여기서만 new)
```

| 층 | 한 줄 | Delphi로 치면 |
|---|---|---|
| Models | 데이터가 **어떻게 생겼나** | 레코드 / `TField` 묶음 |
| Data | 데이터를 **어디서 어떻게 가져오고 저장하나** | `TDataModule` + `TUniQuery` |
| ViewModels | 화면이 **지금 어떤 상태이고 무엇을 할 수 있나** | 폼 `.pas`에서 컨트롤 조작을 뺀 나머지 |
| Views | 그걸 **어떻게 보여 주나** | `.dfm` |
| App 조립 | 누가 무엇을 만들어 연결하나 | `.dpr`의 `CreateForm` 순서 |

### 생성자로 Repository 받기

```csharp
public MainViewModel(IProductRepository repository)
{
    _productRepository = repository;
}
```

| | VM이 직접 `new ProductRepository(...)` | 생성자로 받기 |
|---|---|---|
| VM이 아는 것 | SQLite 구현, 연결 문자열 | "목록을 주는 무언가"(인터페이스)뿐 |
| DB 없이 테스트 | 불가 | 가짜 Repository를 넘기면 됨 |
| DB 교체 | VM 수정 | `App`에서 넘기는 것만 교체 |

이것이 **생성자 주입**이고, 다음 차시 DI 컨테이너의 출발점이다. 여러 화면이 같은 Repository를 받아 쓴다 (화면마다 VM, 엔터티마다 Repository).

### StartupUri 대신 OnStartup

`StartupUri`는 WPF가 창만 `new`해 준다 → DB 준비를 먼저 할 수 없고 VM에 Repository를 넘길 수 없다. 그래서 지우고 직접 조립한다.

```csharp
protected override async void OnStartup(StartupEventArgs e)   // 시작 이벤트 자리라 async void 허용
{
    base.OnStartup(e);
    const string connStr = "Data Source=products.db";         // 경로 없음 → 실행 파일 폴더(bin\Debug\...)에 생성

    await new DbInitializer(connStr).InitializeAsync();
    var vm = new MainViewModel(new ProductRepository(connStr));
    new MainWindow { DataContext = vm }.Show();
    await vm.LoadCommand.ExecuteAsync(null);
}
```

- `StartupUri`를 남겨 두면 창이 두 개 뜬다.
- 코드비하인드(`MainWindow.xaml.cs`)에는 `InitializeComponent()`만 남는다.
- 파일을 폴더로 옮기면 네임스페이스가 자동으로 안 바뀐다: `x:Class`, `.xaml.cs`의 `namespace`, 경로를 직접 맞춘다. 디자이너가 안 뜨면 다시 빌드 → `obj` 삭제.

---

## 5.2 Data 층

### DbInitializer

```csharp
CREATE TABLE IF NOT EXISTS PRODUCT (       -- DROP 하지 않음 (저장한 데이터 유지)
    CODE TEXT PRIMARY KEY, NAME TEXT NOT NULL, CATEGORY TEXT NOT NULL,
    PRICE NUMERIC NOT NULL, STOCK INTEGER NOT NULL, IS_ACTIVE INTEGER NOT NULL);

var count = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM PRODUCT");
if (count > 0) return;                     // 비어 있을 때만 샘플
await conn.ExecuteAsync(insertSql, seeds); // 목록을 넘기면 항목마다 반복 실행
```

- SQLite에는 `decimal`, `bool`이 없다 → `NUMERIC`, `INTEGER(0/1)`로 저장, Dapper가 C# 타입으로 바꿔 준다.
- `12800m`의 `m`은 decimal 리터럴.

### 조회: 조건이 있을 때만 적용되는 WHERE

```sql
SELECT CODE, NAME, CATEGORY, PRICE, STOCK, IS_ACTIVE AS IsActive
  FROM PRODUCT
 WHERE (@Keyword  IS NULL OR NAME LIKE '%' || @Keyword || '%' OR CODE LIKE '%' || @Keyword || '%')
   AND (@Category IS NULL OR CATEGORY = @Category)
 ORDER BY CODE
```

- Dapper는 컬럼↔속성을 대소문자 무시로 맞추지만 밑줄은 못 맞춘다 → `IS_ACTIVE AS IsActive`.
- 매개변수가 `null`이면 그 조건은 무시. **`""`는 `null`이 아니다** → `CATEGORY = ''`가 되어 0건.
- SQLite `LIKE`는 영문 대소문자를 구분하지 않는다. `=`는 정확히 일치.
- 반환은 `IReadOnlyList<Product>`: "결과를 건네주는 상자". 화면용 `ObservableCollection`은 VM이 만든다 (Data는 화면을 모름).

### 저장·삭제

```csharp
const string sql = "UPDATE PRODUCT SET NAME = @Name, ... WHERE CODE = @Code";
var rows = await conn.ExecuteAsync(new CommandDefinition(sql, p, cancellationToken: ct));   // p를 그대로: @이름 = 속성 이름
if (rows == 0) throw new InvalidOperationException($"상품 {p.Code}을(를) 찾을 수 없습니다.");
```

- **`await`를 빠뜨리면** 결과가 숫자가 아니라 `Task`이고, 실행이 끝나기 전에 `using`이 연결을 닫을 수 있다.
- `ct`는 `CommandDefinition`으로 넘긴다.
- 영향 행 0건 = 그 사이 누가 지움 → 맥락 있는 예외.

---

## 5.3 ViewModel: 목록과 검색

```csharp
public ObservableCollection<Product> Products { get; } = new();
[ObservableProperty] public partial string Keyword { get; set; } = "";
[ObservableProperty] public partial string SelectedCategory { get; set; } = "전체";
public IReadOnlyList<string> Categories     { get; } = ["전체", "음료", "원두", "소모품"];   // 검색용
public IReadOnlyList<string> EditCategories { get; } = ["음료", "원두", "소모품"];            // 편집용 ("전체" 없음)

[RelayCommand(IncludeCancelCommand = true, CanExecute = nameof(CanLoad))]
private async Task LoadAsync(CancellationToken ct)
{
    var key      = string.IsNullOrWhiteSpace(Keyword) ? null : Keyword.Trim();
    var category = SelectedCategory == "전체" ? null : SelectedCategory;     // 화면 표현 → null
    var list = await _productRepository.GetListAsync(key, category, ct);
    Products.Clear();
    foreach (var p in list) Products.Add(p);
}
```

- 바뀌지 않는 목록은 `[ObservableProperty]` 없이 `{ get; }`만 (setter가 열리지 않게).
- 건수는 계산 속성 없이 `{Binding Products.Count, StringFormat='총 {0}건'}`. `ObservableCollection`이 `Count` 알림을 스스로 보낸다. `[NotifyPropertyChangedFor]`는 `[ObservableProperty]`에만 효과가 있고, 목록 안의 변화는 컬렉션이 알린다.

### `[ObservableProperty]` 두 가지 문법

| | 필드에 | partial 속성에 (이 프로젝트) |
|---|---|---|
| 모양 | `private string _keyword = "";` | `public partial string Keyword { get; set; } = "";` |
| 생기는 이름 | 규칙으로 `Keyword` | **쓴 이름 그대로** |
| 함정 | 코드에서 필드 `_keyword`를 직접 써 알림 누락 | 이름에 `_`를 붙이면 속성 이름이 `_keyword`가 됨 |

한 프로젝트 안에서는 하나로 통일. partial 속성은 C# 13(.NET 9) 이상.

### 필드 / 계산 속성 / 알림 속성

| | 모양 | 값 넣기 | 쓰는 곳 |
|---|---|---|---|
| 필드 | `private bool _x;` | 가능, **바인딩·알림 불가** | 내부 보관 |
| 계산 속성 | `public bool IsCodeReadOnly => !IsNew;` | 불가 | 다른 값으로 **계산**되는 것 |
| 알림 속성 | `[ObservableProperty] public partial bool IsDirty { get; set; }` | 가능 + 알림 | 코드가 **직접 넣는** 것 (`StatusMessage`, `IsDirty`) |

메서드(`IsCodeReadOnly()`)는 바인딩되지 않는다. 기준: **"이 값을 누가 정하나?"**

---

## 5.4 편집용 사본과 저장 흐름

![선택·편집·저장 흐름](docs/02-edit-save.png)

### 왜 사본인가

목록의 원본을 바로 고치면 저장 전에 목록이 바뀌고, 취소할 원래 값이 없다. 그래서 폼은 **복사본**을 고친다.

```csharp
public partial class ProductForm : ObservableValidator
{
    // Code, Name, Category, Price, Stock, IsActive  ([ObservableProperty] + 검증 규칙)

    public static ProductForm From(Product p) => new() { Code = p.Code, Name = p.Name, ... };   // Product → 사본
    public Product ToProduct() => new() { Code = Code, Name = Name, ... };                     // 사본 → 새 Product
}
```

| | `From` | `ToProduct` |
|---|---|---|
| 형태 | `static` (객체 없이 클래스 이름으로, Delphi `class function`) | 인스턴스 메서드 |
| 호출 | `ProductForm.From(SelectedProduct)` | `Editing.ToProduct()` |

`Product`(Model)는 알림 없는 순수 데이터로 둔다. 알림·검증은 화면용 사본의 몫.

### 상태가 바뀌는 자리

```csharp
partial void OnSelectedProductChanged(Product? value)                 // 선택이 바뀌면
{
    Editing = value is null ? null : ProductForm.From(value);
    if (value is not null) IsNew = false;                             // 기존 상품을 고르면 신규 해제
}

partial void OnEditingChanged(ProductForm? oldValue, ProductForm? newValue)   // 사본이 바뀌면 (선택·취소·신규 어느 이유든)
{
    if (oldValue is not null) oldValue.PropertyChanged -= Editing_PropertyChanged;
    if (newValue is not null) newValue.PropertyChanged += Editing_PropertyChanged;
    IsDirty = false;
}

private void Editing_PropertyChanged(object? s, PropertyChangedEventArgs e) => IsDirty = true;   // 사본의 값이 바뀌면
```

- 구독 대상은 **사본**(벨이 있음). 원본 `Product`는 벨이 없어 구독할 것이 없다 → old/new가 필요한 곳은 `OnEditingChanged`.
- `IsDirty` 초기화를 `OnEditingChanged`에 두면 취소·신규·저장 후에도 따로 신경 쓸 필요가 없다.
- `IsDirty`(dirty = 손댄 상태, Delphi `DataSet.Modified`)는 "한 번이라도 고쳤나". 같은 값으로 되돌려도 `true` (원본과 비교하려면 별도 구현).

### 신규·취소·저장

```csharp
private void New()
{
    SelectedProduct = null;                                            // ① 순서 중요: 이게 Editing을 null로 만든 뒤
    Editing = new ProductForm { IsActive = true, Category = "음료" };  // ② 빈 사본
    IsNew = true;                                                      // ③
}

private void CancelEdit()
{
    if (SelectedProduct is null) { Editing = null; IsNew = false; return; }   // 신규 중 취소
    Editing = ProductForm.From(SelectedProduct);                               // 원본으로 다시
}

private async Task SaveAsync(CancellationToken ct)
{
    IsBusy = true;
    try
    {
        var saved = Editing!.ToProduct();                              // 원본이 아니라 사본을 저장
        if (IsNew) { await _repo.InsertAsync(saved, ct); Products.Add(saved); }
        else       { await _repo.UpdateAsync(saved, ct); Products[Products.IndexOf(SelectedProduct!)] = saved; }
        SelectedProduct = saved;                                       // 새 사본, IsDirty = false
        IsNew = false;
        StatusMessage = $"저장됨: {saved.Code}";
    }
    catch (DuplicateCodeException ex) { StatusMessage = ex.Message; }  // 실패하면 목록 반영까지 가지 않음
    finally { IsBusy = false; }
}
```

- **행 바꿔 끼우기**(`Products[index] = saved`): `Product`엔 알림이 없어 원본을 고치면 그리드가 모른다. 교체는 컬렉션 알림이라 그 행이 다시 그려진다.
- `IsNew`를 사본 변경 핸들러에서 풀면 안 된다 → 신규 입력 중 Update로 가서 **같은 코드의 기존 상품을 덮어쓴다**.
- 목록 반영은 저장 성공 다음에(`try` 안). `catch` 뒤로 이어지면 DB엔 없는데 목록에 추가된다.

| 반영 방법 | 장점 | 단점 |
|---|---|---|
| 바꿔 끼우기 (지금) | 쿼리 없음, 선택·위치 유지 | 내가 보낸 값 기준, 검색 조건에 안 맞아도 남음 |
| 다시 조회 | DB 그대로 | 매번 쿼리, 선택·스크롤 초기화 |

---

## 5.5 버튼 실행 조건

| 상황 | 신규 | 저장 | 취소 | 삭제 | 조회 |
|---|---|---|---|---|---|
| 선택 없음 | ● | | | | ● |
| 기존 선택, 변경 없음 | ● | | | ● | ● |
| 기존 선택, 변경 있음 | ● | ● | ● | ● | ● |
| 신규 입력 중 | ● | ● (입력 있으면) | ● (입력 있으면) | | ● |
| DB 작업 중 (`IsBusy`) | | | | | |

```csharp
private bool CanSave()       => IsDirty && !IsBusy && Editing is not null && !Editing.HasErrors;
private bool CanCancelEdit() => IsDirty && !IsBusy;
private bool CanDelete()     => SelectedProduct is not null && !IsNew && !IsBusy;
private bool CanNew()        => !IsBusy;
private bool CanLoad()       => !IsBusy;

[ObservableProperty]
[NotifyCanExecuteChangedFor(nameof(NewCommand))]      // 조건에 IsBusy를 쓰는 모든 Command에 벨
[NotifyCanExecuteChangedFor(nameof(SaveCommand))]
[NotifyCanExecuteChangedFor(nameof(CancelEditCommand))]
[NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
[NotifyCanExecuteChangedFor(nameof(LoadCommand))]
[NotifyPropertyChangedFor(nameof(IsNotBusy))]         // 계산 속성에는 PropertyChanged
public partial bool IsBusy { get; set; }
public bool IsNotBusy => !IsBusy;                     // 목록·폼 Grid의 IsEnabled에 바인딩 (부모가 꺼지면 안쪽 전부 꺼짐)
```

| 속성(attribute) | 대상 | 하는 일 |
|---|---|---|
| `NotifyPropertyChangedFor` | 계산 **속성** | "다시 읽어" |
| `NotifyCanExecuteChangedFor` | **Command** | "다시 물어봐" |

- 조건 메서드를 공유해도 **벨은 Command마다** 붙여야 한다 (저장 버튼이 안 켜졌던 원인).
- 조건 메서드가 없는 Command는 벨을 받아도 늘 실행 가능.
- `AsyncRelayCommand`는 **자기 자신만** 실행 중에 끈다 → 다른 버튼까지 막으려면 `IsBusy`.
- 동작마다 조건을 따로 두되(저장 ≠ 취소), 작업 중 잠금처럼 공통인 것은 상태 하나로.
- 삭제처럼 `await`가 있는 동작은 시작 시점의 대상을 지역 변수(`var target = SelectedProduct;`)로 잡아 둔다.

| | `UpdateUiState()` 한 곳 (비동기 차시) | Command별 `CanExecute` |
|---|---|---|
| 빠뜨리기 쉬운 것 | 호출 누락 | `[NotifyCanExecuteChangedFor]` 누락 |
| 버튼·메뉴·단축키 공유 | 각각 손으로 | 자동 |

---

## 5.6 상세 폼 XAML

```xml
<Window.Resources>
    <BooleanToVisibilityConverter x:Key="BoolToVis"/>
</Window.Resources>

<!-- 폼은 VM 기준 그대로 두고 경로로 사본에 접근 -->
<TextBox  Text="{Binding Editing.Name, UpdateSourceTrigger=PropertyChanged}"/>
<TextBox  Text="{Binding Editing.Code}" IsReadOnly="{Binding IsCodeReadOnly}"/>
<ComboBox ItemsSource="{Binding EditCategories}" SelectedItem="{Binding Editing.Category}"/>
<CheckBox IsChecked="{Binding Editing.IsActive}"/>

<!-- 수정됨 배지 -->
<Border CornerRadius="10" Background="#FEF3C7" Padding="8,1"
        Visibility="{Binding IsDirty, Converter={StaticResource BoolToVis}}">
    <TextBlock Text="수정됨" FontSize="11" Foreground="#B45309"/>
</Border>
```

| 방법 | 바인딩 | VM의 목록·Command | 맞는 경우 |
|---|---|---|---|
| A. 경로 `Editing.Name` (지금) | 조금 김 | 그냥 씀 | 폼이 한 Grid에 섞여 있을 때 |
| B. 폼 영역 `DataContext="{Binding Editing}"` | `Name` | `RelativeSource` 필요 | 폼 영역이 따로 묶이고 칸이 많을 때 |

- `Editing`이 `null`이면 경로 중간이 비어 칸들이 오류 없이 빈칸.
- **Converter**: 바인딩 중간의 타입 통역사. `Visibility`는 bool이 아니라 `Visible/Hidden/Collapsed` → `BooleanToVisibilityConverter`(false → `Collapsed`, 자리도 안 차지). `StringFormat`은 글자로 바꾸는 것만 가능. 반대 값(`!IsNew`)은 기본 변환기가 없어 계산 속성으로.
- ComboBox는 `Text`가 아니라 `SelectedItem`.
- 입력칸에 `StringFormat=N0` + `PropertyChanged`를 같이 쓰면 입력 중 쉼표가 끼어들어 커서가 튄다.
- 목록 셀 오른쪽 정렬은 `ElementStyle` (컬럼은 셀의 설계도라 자식을 넣을 수 없음): `<DataGridTextColumn ElementStyle="{StaticResource RightCell}" Binding="{Binding Price, StringFormat=N0}"/>`

---

## 5.7 검증

![검증 흐름](docs/03-validation.png)

### 규칙

```csharp
public partial class ProductForm : ObservableValidator          // ObservableObject + 검증
{
    [ObservableProperty]
    [NotifyDataErrorInfo]                                       // 값이 바뀌면 검사 (없으면 규칙이 있어도 검사 안 함)
    [Required(ErrorMessage = "상품명을 입력하세요.")]
    [MaxLength(50, ErrorMessage = "50자 이내로 입력하세요.")]
    public partial string Name { get; set; } = "";

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [RegularExpression(@"^P-\d{4}$", ErrorMessage = "형식은 P-숫자 4자리입니다.")]
    public partial string Code { get; set; } = "";
}
```

- 규칙은 `System.ComponentModel.DataAnnotations` (Delphi `TField.Required`, `MinValue/MaxValue`와 비슷).
- 저장 조건에 `!Editing.HasErrors`. 오류가 생기고 사라질 때 저장 벨이 가도록 VM이 사본의 **`ErrorsChanged`**도 구독한다 (`PropertyChanged` 구독 옆에서 `-=`/`+=`).
- 신규 직후 손대지 않은 칸은 아직 검사 전 → 저장 직전에 `Editing.ValidateAllProperties()`.

### 화면 표시: ErrorTemplate (Style 하나로 모든 칸)

```xml
<ControlTemplate x:Key="ErrorBelow">
    <DockPanel>
        <TextBlock DockPanel.Dock="Bottom" Foreground="#D32F2F" FontSize="11"
                   Text="{Binding [0].ErrorContent}"/>          <!-- 그 칸의 첫 번째 오류 -->
        <Border BorderBrush="#D32F2F" BorderThickness="1">
            <AdornedElementPlaceholder/>                        <!-- 원래 칸 자리 -->
        </Border>
    </DockPanel>
</ControlTemplate>

<Style x:Key="EditTextBox" TargetType="TextBox">
    <Setter Property="Margin" Value="0,0,0,8"/>
    <Setter Property="Validation.ErrorTemplate" Value="{StaticResource ErrorBelow}"/>
    <Style.Triggers>
        <Trigger Property="Validation.HasError" Value="True">
            <Setter Property="Margin" Value="0,0,0,24"/>        <!-- 템플릿은 자리를 차지하지 않아서 메시지 자리를 만듦 -->
        </Trigger>
    </Style.Triggers>
</Style>
```

### 숫자칸에 글자 (`abc`)

바인딩이 글자 → `decimal` 변환에 실패하면 **setter가 호출되지 않는다**. 화면은 빨간 테두리, VM은 마지막 정상 값을 들고 `HasErrors = false` → 저장하면 화면과 다른 값이 저장된다.

| | A. 사본 속성을 `string`으로 (권장) | B. 바인딩 오류를 VM에 전달 |
|---|---|---|
| 오류 위치 | VM (`HasErrors`에 포함) | 화면 (따로 넘겨받아야 함) |
| 테스트 | VM만으로 | 화면 필요 |

A: `ProductForm.Price`는 `string` + `[RegularExpression(@"^\d+$")]`, `ToProduct()`에서 `decimal.Parse`. Model은 `decimal` 그대로, **입력 중인 글자는 사본이 받는다** (Delphi `TEdit.Text` → `StrToFloat`).

### 중복 코드

`[Required]` 같은 규칙은 값 하나만 본다. 중복은 DB를 봐야 하므로 **저장 시 DB 오류로 판단**하고, 그 번역은 **Repository**가 한다.

```csharp
catch (SqliteException ex) when (ex.SqliteErrorCode == 19)     // 19 = 제약 조건 위반
{
    throw new DuplicateCodeException(p.Code);                  // 업무 의미의 예외로
}
```

- VM이 SQLite 오류 코드를 알면 DB 교체 시 VM까지 고쳐야 한다.
- 입력 중 미리 조회(`ExistsAsync`)는 편의 기능일 뿐, 그 사이에 누가 넣을 수 있으니 DB 오류 처리는 반드시 필요 (check-then-act 문제).

### 규칙을 어디에 두나

| 종류 | 위치 | 이유 |
|---|---|---|
| 입력 형식 (필수, 숫자인지, 길이) | 화면용 사본 | 화면마다 입력 방식이 다를 수 있음 |
| 업무 규칙 (단가 ≥ 0 등) | Model 또는 별도 검사 클래스 | 어느 화면에서 저장하든 같아야 함 |
| 최종 보증 | DB 제약 (`NOT NULL`, `PRIMARY KEY`, `CHECK`) | 프로그램 실수도 막음 |

---

## 5.8 겪은 오류와 원인

| 증상 / 오류 | 원인 | 해결 |
|---|---|---|
| 폴더 이동 후 디자이너가 안 뜸 | 네임스페이스·`x:Class`·`StartupUri` 불일치, 옛 자동 생성 파일 | 세 곳 맞추고 다시 빌드, `obj` 삭제 |
| 조회 결과 0건 | VM이 `""`를 넘김 → `CATEGORY = ''` | `null`로 넘김 |
| `foreach`로 결과를 돌 수 없음 | `await` 누락 → `list`가 `Task` | `await` |
| 분류 ComboBox가 비어 있음 | partial 속성 이름에 `_` (`_categories`) | 속성 이름 그대로 `Categories` |
| `{Binding IsActive}` 대비 Model 속성 `isActive` | 바인딩은 대소문자 구분 | `IsActive` |
| VM 생성자에서 접근 수준 오류 | internal 인터페이스를 public 생성자가 받음 | `public interface` |
| 건수가 안 바뀜 | `[NotifyPropertyChangedFor]`를 일반 속성에 붙임 + XAML 글자 고정 | `Products.Count` 바인딩 |
| 상세 폼 행이 잘림 | 행 높이 `20` 고정 | `Auto` + `Margin` |
| 셀 안에 TextBlock 넣으니 XAML 오류 | 컬럼은 셀의 설계도 | `ElementStyle` |
| 취소 버튼이 거꾸로 켜짐 | 조건 `!IsDirty` | `IsDirty` |
| `IsDirty`가 화면에 안 반영 | 필드로 선언 | `[ObservableProperty]` 속성 |
| 고친 내용이 저장 안 됨, 신규 저장 안 됨 | 사본이 아니라 원본(`SelectedProduct`) 저장, 신규면 null이라 return | `Editing.ToProduct()` |
| 저장 버튼이 안 켜짐 | `IsDirty`가 취소에만 벨 | `[NotifyCanExecuteChangedFor(nameof(SaveCommand))]` |
| 신규 입력 중 코드 칸이 잠기고 Update로 감 → 기존 상품 덮어씀, `ArgumentOutOfRangeException` | `IsNew = false`를 사본 변경 핸들러에 둠, `IndexOf(null) = -1` | `OnSelectedProductChanged`로 이동 |
| 저장 실패인데 목록에 추가되고 "저장됨" | `catch` 뒤로 진행 | 목록 반영을 `try` 안으로 |
| `StatusMessage`에 대입 불가 | get만 있는 계산 속성으로 만듦 | 알림 속성 |
| `IsCodeReadOnly`를 바인딩 못 함 | 메서드로 만듦 `()` | 계산 속성 `=>` |
| 저장 중 다른 버튼이 눌림 | `AsyncRelayCommand`는 자기만 끔 | `IsBusy` + 모든 조건과 벨 |
| 목록 잠금이 안 됨 | 계산 속성에 `NotifyCanExecuteChangedFor` | `NotifyPropertyChangedFor` |
| 신규 코드 입력 불가 | `IsCodeReadOnly => !IsNew \|\| !IsBusy` (평소 항상 true) | `!IsNew`, 잠금은 `IsNotBusy`로 |
| 시작 시 `NullReferenceException` (검증) | `CanSave`에서 `Editing.HasErrors` (Editing null) | `Editing is not null &&` |
| 분류 규칙이 검사 안 됨 | `[NotifyDataErrorInfo]` 누락 | 추가 |

---

---

# 6차시. DI 컨테이너 (Microsoft.Extensions.DependencyInjection)

**목표**: 5차시 `App.OnStartup`에서 손으로 하던 `new`와 전달을 컨테이너에 맡긴다. 미뤄 둔 확인 창(삭제 확인, 닫기 확인)을 `IDialogService`로 VM에 넣어, VM이 화면을 모르는 상태를 유지한다.

## 실습 단계

| 단계 | 한 일 | 관찰한 것 / 핵심 |
|---|---|---|
| 1 | 패키지 설치, Repository·VM 등록, `GetRequiredService`로 꺼내기 | 컨테이너가 VM 생성자를 보고 Repository를 찾아 넣음 |
| 2 | 창도 생성자로 VM을 받게, 생명 주기 | 상태 있는 것(VM, 창)은 Transient, 상태 없는 서비스는 Singleton |
| 3 | `IDialogService`로 삭제 확인 | VM 생성자에 매개변수를 추가해도 **App은 등록 한 줄만** |
| 4 | 신규·창 닫기 전 "변경 내용을 버릴까요?" | 판단은 VM(`CanClose()`), 이벤트 연결은 창 |
| 5 | 가짜 Repository로 교체 (설명) | 등록 한 줄로 구현 교체. 가짜로 확인할 수 있는 것과 없는 것 |

## 핵심 세 줄

- **DI(의존성 주입)** = 필요한 것을 생성자로 받기 (5차시에 이미 함). **DI 컨테이너** = 그 `new`와 전달을 자동으로 해 주는 도구.
- 등록은 "이 타입을 달라고 하면 이걸 줘". 컨테이너는 **생성자를 거꾸로 따라가며** 필요한 것을 만들어 넣는다.
- **상태를 가진 것은 Transient, 상태 없는 서비스는 Singleton.**

## 6.1 등록과 꺼내기

![컨테이너 조립](docs/04-di-resolve.png)

```csharp
public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        const string connStr = "Data Source=products.db";
        await new DbInitializer(connStr).InitializeAsync();

        var services = new ServiceCollection();                                        // 등록 목록
        services.AddSingleton<IProductRepository>(sp => new ProductRepository(connStr));
        services.AddSingleton<IDialogService, DialogService>();
        services.AddTransient<MainViewModel>();
        services.AddTransient<MainWindow>();
        Services = services.BuildServiceProvider();                                    // 컨테이너 완성

        var window = Services.GetRequiredService<MainWindow>();                        // 창 하나만 달라고 함
        window.Show();
        if (window.DataContext is MainViewModel vm) await vm.LoadCommand.ExecuteAsync(null);
    }
}
```

| 메서드 | 의미 |
|---|---|
| `new ServiceCollection()` | "무엇을 어떻게 만들지" 적는 빈 목록. 아직 아무것도 안 만듦 |
| `BuildServiceProvider()` | 목록으로 실제 컨테이너를 만듦. 이후 등록 추가 불가 |
| `GetRequiredService<T>()` | `T`를 만들어 줌. 등록이 없으면 **예외** (`GetService`는 조용히 `null`) |

### 등록 형태 세 가지

| 형태 | 뜻 | 언제 |
|---|---|---|
| `AddTransient<MainViewModel>()` | 그 클래스를 달라면 그 클래스를 만듦 | 인터페이스 없이 쓰는 VM, 창 |
| `AddSingleton<IDialogService, DialogService>()` | **앞(달라는 타입) → 뒤(만들 클래스)**. 생성자는 컨테이너가 알아서 | 생성자 매개변수가 없거나 모두 등록된 타입 |
| `AddSingleton<IProductRepository>(sp => new ProductRepository(connStr))` | **만드는 방법을 직접** 알려 줌 | 생성자에 `string` 같은 등록 안 된 값이 필요할 때 |

- 인터페이스는 `new` 할 수 없으니 "그 자리에 넣을 클래스"를 짝으로 알려 준다.
- `sp`는 컨테이너 자신. 만들 때 다른 등록된 것이 필요하면 `sp.GetRequiredService<...>()`.
- `connStr`까지 컨테이너가 알게 하려면 설정 객체(`DbOptions`)를 등록하고 Repository가 그걸 생성자로 받게 한다 (실무는 `appsettings.json` + `Microsoft.Extensions.Configuration`).

### 손으로 vs 컨테이너

| | 손으로 `new` | 컨테이너 |
|---|---|---|
| 순서·전달 | 직접 (Repository → VM → 창) | 생성자를 보고 자동 |
| VM 생성자에 매개변수 추가 | VM을 `new` 하는 **모든 곳** 수정 | **등록 한 줄** |
| 빠뜨리면 | 컴파일 오류 (바로 앎) | **꺼낼 때** 실행 예외: `Unable to resolve service for type 'IProductRepository' while attempting to activate 'MainViewModel'` |
| 구현 교체 (가짜) | `new` 하는 곳 수정 | 등록 한 줄 |

등록 누락을 시작할 때 잡으려면 `BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true })`.

**Delphi 비교**: `.dpr`에서 `CreateForm` 순서를 직접 정하던 것 → 등록만 하면 순서는 컨테이너가. 전역 `DataModule1`을 꺼내 쓰던 것 → Singleton을 **생성자로 넣어 받음** (받는 쪽은 출처를 모름).

## 6.2 창도 생성자로, 처음 조회 위치

```csharp
public partial class MainWindow : Window
{
    private readonly MainViewModel _vm;

    public MainWindow(MainViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;
        _vm = vm;
        // 선택: 창이 열릴 때 VM이 스스로 조회 → App이 VM을 몰라도 됨
        // Loaded += async (_, _) => await vm.LoadCommand.ExecuteAsync(null);
    }
}
```

| 처음 조회 위치 | App이 VM을 아나 | 예외 처리 | 비고 |
|---|---|---|---|
| App에서 `DataContext` 꺼내 호출 (지금) | 앎 | 됨 | 창이 늘면 App에 반복 |
| 창 `Loaded`에서 Command 호출 | **모름** | 됨 | 권장. 코드비하인드엔 "열림 → Command" 한 줄 |
| VM 생성자에서 호출 | 모름 | **사라짐** | 피함. `await` 불가, 객체 생성만으로 DB 조회 |

## 6.3 생명 주기

| 등록 | 의미 | 쓰는 곳 |
|---|---|---|
| `AddSingleton` | 프로그램 전체에서 **하나** | Repository, `DialogService`, 설정, 로그 |
| `AddTransient` | 달라고 할 때마다 **새로** | 창, 화면 VM |
| `AddScoped` | 범위(웹 요청) 안에서 하나 | 주로 웹 |

**창 두 개를 띄운 실험 결과**

| VM 등록 | 생성 횟수 | 한쪽에서 저장 | 한쪽에서 행 선택 |
|---|---|---|---|
| Transient | VM 2, Repository 1 | 다른 창 목록 그대로 (각자 `Products`) | 영향 없음 |
| Singleton | VM 1, Repository 1 | 두 창 목록이 같이 바뀜 | **다른 창도 같은 행 선택, 폼도 같이 바뀜** |

- **화면 VM은 화면 하나의 상태**(선택, 사본, 수정됨, 작업 중)를 가진다 → Singleton이면 창끼리 섞이고, 닫았다 열어도 이전 상태가 남는다.
- **Repository는 상태가 없다**(연결 문자열뿐, 메서드마다 연결을 열고 닫음) → 공유해도 안전. 연결을 필드로 붙잡거나 결과를 쌓아 두는 구조라면 위험.
- 4차시에서 표와 카드가 VM을 공유한 것은 **한 화면 안의 두 모양**이라 의도된 것.

## 6.4 IDialogService

![확인 창 흐름](docs/05-dialog-flow.png)

```csharp
// Services/IDialogService.cs   (VM이 아는 것: WPF 타입 없음)
public interface IDialogService
{
    bool Confirm(string message, string title);
}

// Services/DialogService.cs    (System.Windows는 이 파일에만)
public class DialogService : IDialogService
{
    public bool Confirm(string message, string title)
        => MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
}
```

```csharp
// MainViewModel
public MainViewModel(IProductRepository repository, IDialogService dialogService) { ... }

private async Task DeleteAsync(CancellationToken ct)
{
    IsBusy = true;                                       // 확인 창 동안에도 목록·버튼 잠금
    try
    {
        var target = SelectedProduct;                    // 시작 시점의 대상을 잡아 둠
        if (target is null) return;
        if (!_dialogService.Confirm($"{target.Code}을(를) 삭제할까요?", "삭제 확인")) return;
        await _productRepository.DeleteAsync(target.Code, ct);
        Products.Remove(target);
    }
    finally { IsBusy = false; }
}
```

| 일 | 맡는 곳 | 이유 |
|---|---|---|
| 물어볼지 판단, **문구** | VM | 업무 판단. 같은 `Confirm`을 삭제·닫기·신규에 다른 문구로 재사용 |
| 창 띄우기 (MessageBox냐 커스텀 창이냐) | `DialogService` | 화면 기능 |

- Repository를 인터페이스로 받은 것과 **같은 구조**. 테스트 때는 항상 "예"를 돌려주는 가짜를 등록하면 된다.
- `MessageBox` 동안에도 메시지 루프는 돈다 → 타이머·비동기 이어서 실행 등으로 상태가 바뀔 수 있다. `IsBusy` 잠금과 `target` 지역 변수가 그 대비.
- 새 클래스·인터페이스는 VS 템플릿이 `internal`로 만든다. public 생성자가 받는 타입이면 **만들자마자 `public`** (CS0051).

## 6.5 변경 내용 버림 확인

```csharp
// VM: 판단
private void New()
{
    if (IsDirty && !_dialogService.Confirm("변경 내용을 버리고 새로 만들까요?", "신규")) return;
    ...
}

public bool CanClose()
{
    if (IsBusy) return false;                            // 저장 중에는 닫지 않음
    if (!IsDirty) return true;
    return _dialogService.Confirm("저장하지 않은 변경 내용이 있습니다. 닫을까요?", "닫기");
}

// 창: 이벤트 연결만      <Window ... Closing="Window_Closing">
private void Window_Closing(object sender, CancelEventArgs e) => e.Cancel = !_vm.CanClose();
```

- 비동기 차시 `FormClosing`에서는 판단과 MessageBox가 한 메서드에 섞여 있었다. 지금은 **판단은 VM(테스트 가능), 이벤트는 창**.
- **다른 행 클릭은 이 방식이 어렵다**: 바인딩이 이미 `SelectedProduct`에 값을 넣은 뒤에 VM이 알게 되고, 되돌리면 재진입·화면 선택 어긋남이 생긴다. 실무에서는 **편집 중(`IsDirty`)에는 목록을 잠그거나**, 되돌리기를 `Dispatcher`로 한 박자 늦게 실행한다.

## 6.6 가짜 Repository (설명)

```csharp
// 등록 한 줄만 교체. VM·창·XAML은 그대로
// services.AddSingleton<IProductRepository>(sp => new ProductRepository(connStr));
services.AddSingleton<IProductRepository, FakeProductRepository>();
```

| 결과 | 이유 |
|---|---|
| `[가짜]` 데이터로 CRUD 동작 | VM은 인터페이스만 앎 |
| 고친 파일은 `App.xaml.cs` 한 줄 | DI의 가장 큰 이득 |
| 껐다 켜면 저장 내용 사라짐 | 메모리 `List`. 매번 같은 상태로 시작해서 테스트엔 유리 |
| `products.db`는 여전히 생김 | `DbInitializer`가 App에 `new`로 남아 있음 → 등록해서 꺼내 쓰거나 시작 작업을 인터페이스로 |

| 가짜로 확인 가능 | 진짜로 확인해야 |
|---|---|
| VM 로직, 실행 조건, 화면 흐름, 확인 창 분기 | SQL, 컬럼 매핑, DB 제약, 트랜잭션, 성능 |

가짜도 **진짜와 같은 규칙**(없으면 예외, 중복이면 예외, 복사본 반환)을 지켜야 의미가 있다.

## 6.7 겪은 오류와 원인

| 증상 / 오류 | 원인 | 해결 |
|---|---|---|
| `ServiceCollection`을 찾을 수 없음 | `using`만 쓰고 NuGet 패키지 미설치 | `Microsoft.Extensions.DependencyInjection` 설치 |
| `ProductRepository`를 `AddSingleton<I, T>()`로 등록하면 실패 | 생성자의 `string connStr`을 컨테이너가 모름 | `sp => new ProductRepository(connStr)` |
| VM 생성자 컴파일 오류 (CS0051) | `IDialogService`가 `internal` | `public interface` |
| 등록을 빼면 `InvalidOperationException` | 꺼낼 때 생성자 매개변수를 못 구함 | 등록 추가 (메시지에 빠진 타입 이름이 나옴) |
| 저장 중 닫기를 누르면 닫힘 | `CanClose()`에 `IsBusy` 확인 없음 | 맨 앞에 `if (IsBusy) return false;` |

---

## 다음

WPF·MVVM 로드맵 항목 완료. 다음 로드맵 항목: Delphi 화면 1개를 골라 같은 기능으로 이식.
