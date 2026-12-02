# Script Özeti — PlatformGame

Bu dosya `Assets/Scripts/Runtime/` altındaki tüm scriptlerin görevini ve birbirleriyle
bağlantısını özetler. **Sonraki çalışmalarda önce bu dosya okunur**, ardından ilgili
script açılır. Script eklenir/değişirse bu dosya güncellenir.

Son güncelleme: 2026-10-04 (GameOverManager: ölüm sonrası Game Over paneli)

---

## 1. Genel Mimari

Üç katman var:

- **`PayeGames.Platformer.Player`** — oyuncu: input, hareket, can, animasyon.
- **`PayeGames.Platformer.Hazards`** — tuzaklar/engeller: hasar, trambolin, düşen
  platform, çark, dikenli top.
- **`PayeGames.Platformer.Collectables`** — toplanabilir nesneler (civata, enerji çekirdeği, kalkan).
- **`PayeGames.Platformer.Enemies`** — düşman davranışları (devriye, taret).
- **`PayeGames.Platformer.UI`** — HUD (can barı, civata sayacı).
- **`PayeGames.Platformer.Audio`** — ses efektleri (SO event kanalı + sahnedeki çalar) ve arka plan müziği.
- **`PayeGames.Platformer`** (kök) — paylaşılan sabitler (`AnimatorParams`, `GameTags`)
  ve oyun genelindeki sayaçlar (`GameManager`).

Bağımlılık yönü **tek taraflı**: `Hazards → Player`. Player tarafı hiçbir hazard
sınıfını tanımaz; hazard'lar oyuncuyu `GetComponentInParent<T>()` ile bulur.
Oyuncu içinde ise iletişim `PlayerHealth` üzerindeki C# event'leri ile yapılır
(`PlayerAnimationController`, `PlayerHealth`'e geri referans vermez).

```
        AnimatorParams / GameTags   (paylaşılan sabitler)
                  ▲          ▲
      ┌───────────┘          └────────────┐
      │                                   │
  Player katmanı                     Hazards katmanı
  ┌──────────────────────┐           ┌───────────────────────┐
  │ PlayerController     │◄──────────┤ Trampoline            │  ApplyLaunch()
  │  (hareket/input)     │◄──────────┤ FallingPlatform       │  (sadece varlık kontrolü)
  │        ▲             │           │ GearController        │  (oyuncudan bağımsız)
  │        │ ApplyKnockback()        │ SpikeBallManager      │  (oyuncudan bağımsız)
  │ PlayerHealth ────────┼───────────┤ DamageTrigger         │  TakeDamage()
  │  (can + event'ler)   │           └───────────────────────┘
  │        │ OnDamaged
  │        ▼
  │ PlayerAnimationController
  └──────────────────────┘
```

---

## 2. Paylaşılan Sabitler

### `AnimatorParams.cs` — `PayeGames.Platformer`
Tüm Animator parametrelerinin `static readonly int` hash'leri. Script içinde
animator string'i yazılmaz; herkes buradan okur.

| Parametre | Kullanan |
|---|---|
| `XVelocity`, `YVelocity`, `IsGrounded`, `IsWallSliding`, `Hit` | `PlayerAnimationController` |
| `Jumping` | `Trampoline` |
| `FallingOff` (Animator'da `"Off"`) | `FallingPlatform` |
| `IsWalking` | `PatrolEnemy` |

**Yeni animasyon eklerken parametre önce buraya eklenir.**

### `GameTags.cs` — `PayeGames.Platformer`
Tag sabitleri. Şu an sadece `Player`. Kullanan: `DamageTrigger`.

---

## 3. Player Katmanı (`PayeGames.Platformer.Player`)

### `PlayerController.cs` (398 satır) — merkez sınıf
Oyuncunun tüm hareket mantığı. `[RequireComponent(typeof(Rigidbody2D))]`.
Input `Update`'te okunur, fizik `FixedUpdate`'te uygulanır.

**Yetenekler:** yatay hareket, çift zıplama (`MaxJumpCount = 2`), coyote time,
dash (süre + cooldown), duvar kayması (wall slide) + hızlı düşüş, duvardan
zıplama (wall jump), knockback, harici fırlatma (launch).

**Input:** yeni Input System, `InputActionReference` ile serialize edilir
(`moveAction`, `jumpAction`, `dashAction`). `OnEnable`/`OnDisable`'da enable/disable edilir.

**Zemin/duvar kontrolü:** `groundCheck` + `Physics2D.OverlapCircle`,
`wallCheck` + `Physics2D.Raycast`, `groundLayer` LayerMask üzerinden.
Her ikisi de Gizmo ile sahnede çizilir (yeşil/kırmızı/cyan).

**Dışarıya açık API — diğer scriptlerin kullandığı yer burası:**

| Üye | Tip | Kim kullanıyor |
|---|---|---|
| `IsGrounded` | `bool` get | `PlayerAnimationController` |
| `IsWallSliding` | `bool` get | `PlayerAnimationController` |
| `IsDashing` | `bool` get | (şu an kullanılmıyor, dışa açık) |
| `ApplyKnockback()` | metot | `PlayerHealth.TakeDamage()` |
| `ApplyLaunch(dir, force)` | metot | `Trampoline` |
| `enabled = false` | — | `PlayerHealth.Die()` input'u kesmek için kapatır |

**Kilit mekanizması:** `IsWallJumpLocked`, `IsKnockbackLocked`, `IsLaunchLocked` —
bu süreler boyunca yatay input hızı ezmez (savrulma korunur).

---

### `PlayerHealth.cs` (98 satır) — can ve olay yayıcısı
Can değerini tutar; hasar/iyileşme/ölüm mantığı burada. UI ve diğer sistemler
**event dinler**, bu sınıfa geri referans vermez.

**Event'ler:**
- `OnHealthChanged(current, max)` — `Start`'ta bir kez de yayınlanır ki UI ilk değeri yakalasın.
- `OnDamaged()` — ölümcül olmayan hasar (hit animasyonu, ses). Dinleyen: `PlayerAnimationController`, `PlayerAudio`.
- `OnDied()` — obje kapanmadan hemen önce, bir kez. Dinleyen: `PlayerAudio` (opsiyonel ölüm sesi); respawn/UI henüz yok.

**API:** `TakeDamage(int)`, `Heal(int)`, `MaxHealth`, `CurrentHealth`, `IsAlive`.

**Bağlantılar:** `TakeDamage` içinde `PlayerController.ApplyKnockback()` çağırır.
`Die()` içinde `PlayerController.enabled = false`, `Rigidbody2D` hızını sıfırlar,
`OnDied` yayınlar, sonra `gameObject.SetActive(false)`.
Çağıran: `DamageTrigger.TryDealDamage()`.

---

### `PlayerAnimationController.cs` (66 satır) — Animator köprüsü
Hareket kodunu **değiştirmez**, sadece Animator'ı besler. Rigidbody2D ile aynı
objede durur, `animator` referansı child objededir (`Reset()` otomatik bağlar).

`[RequireComponent]`: `Rigidbody2D`, `PlayerController`, `PlayerHealth`.

- `Update`: `XVelocity`, `YVelocity` (Rigidbody2D hızından), `IsGrounded`,
  `IsWallSliding` (PlayerController'dan) beslenir.
- `OnEnable`/`OnDisable`: `PlayerHealth.OnDamaged` → `Hit` trigger'ı.

---

### `PlayerShield.cs` — koruyucu kalkan
Player'ın **kök objesine** eklenir; child'daki kalkan görselini (`shieldVisual`)
açıp kapatır ve aktifken hasarı engeller. **Kalkanın kendi Collider2D'si yoktur** —
hasar zaten tek kapıdan (`PlayerHealth.TakeDamage`) geçtiği için fiziksel engele
gerek kalmaz.

- Alanlar: `shieldVisual`, `defaultDuration` (0 = süresiz), `breakOnHit`
  (ilk engellenen hasarda kırılır), `restartTimerOnPickup`, `logDebugInfo`.
- API: `Activate()` / `Activate(duration)`, `Deactivate()`, `TryBlockDamage()`,
  `IsActive`, `RemainingTime`.
- Event: `OnShieldChanged(bool)` (UI/ikon için), `OnDamageBlocked()` (ses/efekt için).
- `Update` içinde süre sayar, bitince kendini kapatır.
- **Bağlantı:** `PlayerHealth.TakeDamage()` başında `TryBlockDamage()` çağrılır;
  true dönerse can azalmaz ve knockback de uygulanmaz.

---

### `PlayerShieldRotator.cs` — kalkan döndürücü
Player'ın child'ı olan `PlayerShield` objesine eklenir; objeyi kendi Z ekseni
etrafında sabit hızda döndürür. **Tamamen görsel**, başka hiçbir scriptle bağı yok.

- Alanlar: `rotationSpeed` (derece/sn), `rotateClockwise`,
  `compensateParentFlip` (oyuncu `localScale.x` ile flip olduğunda dönüş yönü
  görsel olarak sabit kalsın diye).
- Açıyı kendi içinde biriktirip `localRotation` atar; parent'ın rotasyonundan
  bağımsız ve kümülatif hata yapmaz.

### `PlayerAudio.cs` — oyuncu sesleri
`[RequireComponent(PlayerHealth)]`. `PlayerHealth.OnDamaged` / `OnDied` event'lerini dinler,
`SfxEventChannel.Play(damageClip, damageVolume)` ile sesi sahnedeki `SfxPlayer`'a gönderir.
`PlayerHealth`'e geri referans vermez (event dinleyici).

- Alanlar: `sfxChannel`, `damageClip`, `damageVolume`, `playDamageClipOnDeath`
  (`OnDamaged` öldüren darbede tetiklenmediği için son darbede de ses çalsın diye).
- Ses `SfxPlayer`'da çaldığı için oyuncu ölümde `SetActive(false)` olsa da kesilmez.

---

## 4. Hazards Katmanı (`PayeGames.Platformer.Hazards`)

### `DamageTrigger.cs` (92 satır) — hasar veren engel
Trigger'ına giren oyuncuya hasar verir. Herhangi bir dikene/tuzağa eklenebilir.
`[RequireComponent(typeof(Collider2D))]`, `Reset()` collider'ı trigger yapar.

- Alanlar: `damageAmount`, `damageInterval` (0 ise sadece girişte bir kez), `logDebugInfo`.
- `OnTriggerEnter2D` + `OnTriggerStay2D` → `TryDealDamage`.
- Oyuncu tespiti: `GameTags.Player` tag'i (collider'da veya `attachedRigidbody`'de),
  sonra `GetComponentInParent<PlayerHealth>()`.
- **Bağlantı:** `PlayerHealth.TakeDamage()`. Ölümle ilgilenmez.

### `Trampoline.cs` (106 satır) — fırlatıcı
Trigger'ına giren oyuncuyu **yerel uzaydaki** `localLaunchDirection` yönünde fırlatır;
obje döndürülünce fırlatma yönü de döner. Gizmo ile yön çizilir.

- Alanlar: `launchForce`, `launchCooldown`, `animator`, `logDebugInfo`.
- `OnTriggerEnter2D` + `OnTriggerStay2D` → `TryLaunch`.
- **Bağlantı:** `GetComponentInParent<PlayerController>()` → `ApplyLaunch(dir, force)`
  ve `animator.SetTrigger(AnimatorParams.Jumping)`.
- Prefab: `Assets/Prefabs/Traps/TrambolineTrap.prefab`.

### `FallingPlatform.cs` (173 satır) — düşen platform
Üstüne basılınca titreyip düşer. `[RequireComponent]`: `Rigidbody2D` + `Collider2D`.
`Reset()` Rigidbody'yi Kinematic, collider'ı katı yapar.

- Akış: `OnCollisionEnter2D` → oyuncu mu? → (opsiyonel) üst yüzey teması mı?
  → `FallRoutine()` coroutine: `Off` trigger'ı, `fallDelay` boyunca `Shake()`,
  collider kapat, `bodyType = Dynamic` + `fallGravityScale`, `destroyDelay` sonra `Destroy`.
- Üst temas kontrolü `collision.GetContact(i).point.y` ile yapılır (normal vektörü değil),
  `topContactTolerance` payı `OnDrawGizmosSelected` ile çizilir.
- **Bağlantı:** sadece `PlayerController` **varlığını** kontrol eder, metot çağırmaz.
  `AnimatorParams.FallingOff` kullanır.
- Prefab: `Assets/Prefabs/Traps/FallingPlatform.prefab`.

### `GearController.cs` (124 satır) — hareketli çark
Boş parent objeye eklenir. `waypointsParent` (Positions) altındaki child noktalar
boyunca `gear` Transform'unu ileri-geri taşır, uçlarda `waitAtEnds` kadar bekler,
hareket ederken kendi ekseninde döner. Rota `OnDrawGizmos` ile cyan çizilir.
**Oyuncu koduyla hiçbir bağı yok** — hasar isteniyorsa çarka ayrıca `DamageTrigger` eklenir.

### `SpikeBallManager.cs` (45 satır) — sallanan dikenli top
SpikeBall parent objesine eklenir. `Start`'ta `ballBody`'ye tek seferlik
`AddForce(..., Impulse)` uygular; sarkaç hareketi sonrasında fizikle
(HingeJoint2D + yerçekimi) devam eder. **Oyuncu koduyla bağı yok**; hasar için
topa ayrıca `DamageTrigger` eklenir.

---

## 4.5. Collectables Katmanı (`PayeGames.Platformer.Collectables`)

### `Collectable.cs` — toplanabilir nesne (civata / enerji çekirdeği)
Trigger'ına giren oyuncuyu tespit eder, **türüne göre** etki uygular, sayacı artırır
ve kendini `Destroy` eder. `[RequireComponent(typeof(Collider2D))]`, `Reset()` collider'ı
trigger yapar.

- Alanlar: `type` (`CollectableType`), `amount` (sayaca eklenecek miktar),
  `healAmount` + `requireMissingHealth` (sadece `EnergyCore`),
  `shieldDuration` (sadece `Shield`; 0 ise `PlayerShield.defaultDuration`), `sfxChannel`,
  `pickupClip`, `pickupVolume`, `pickupEffect`, `logDebugInfo`.
- Ses: toplanınca `sfxChannel.Play(pickupClip, pickupVolume)` (nesne hemen yok olduğu
  için kendi AudioSource'u yok). Clip var ama kanal boşsa `Awake`'te uyarı verir.
- Oyuncu tespiti: `GetComponentInParent<PlayerController>()` (tag'e bakmaz).
- `TryApplyEffect()` türe özel etkiyi uygular; `false` dönerse nesne **toplanmaz**
  (ör. can doluyken enerji çekirdeği sahnede bekler). `OnTriggerStay2D` sayesinde
  oyuncu üstündeyken hasar alırsa çekirdek o anda toplanır.
- `isCollected` bayrağı çift sayımı engeller.
- **Bağlantılar:** `GameManager.Instance.AddCollectable(type, amount)`,
  `EnergyCore` için `PlayerHealth.Heal(healAmount)`,
  `Shield` için `PlayerShield.Activate(...)`, ses için `SfxEventChannel.Play(...)`.

### `CollectableType.cs` — `PayeGames.Platformer` (kök)
`Bolt`, `EnergyCore`, `Shield`. Hem `Collectable` hem `GameManager` bu enum'u kullanır;
böylece `GameManager` Collectables namespace'ine bağımlı olmaz.
**Yeni tür eklerken önce buraya, sonra `GameManager.AddCollectable`/`GetCount`
switch'lerine ve `Collectable.TryApplyEffect`'e eklenir.**

---

## 4.6. GameManager (`PayeGames.Platformer`)

### `GameManager.cs` — singleton sayaç merkezi
Sahnedeki bir GameObject'e eklenir; sahnede yoksa ilk erişimde kendini oluşturur
(`Instance` getter). `Awake`'te ikinci kopya kendini `Destroy` eder,
`persistBetweenScenes` açıksa `DontDestroyOnLoad` uygular.

- `[SerializeField] private int collectedBolts`, `collectedEnergyCores` ve `collectedShields` —
  **Inspector'da Play Mode sırasında canlı izlenir**; dışarıya `CollectedBolts` /
  `CollectedEnergyCores` / `CollectedShields` property'leri ile okunur.
- Event: `OnCollectableChanged(CollectableType, int)` — `Start`'ta her tür için
  bir kez de yayınlanır ki UI ilk değerleri yakalasın.
- API: `AddCollectable(CollectableType, int)`, `GetCount(CollectableType)`,
  `ResetCollectables()`.

> Not: `CLAUDE.md` singleton'dan kaçınmayı öneriyor; burada kullanıcı isteğiyle
> bilinçli olarak singleton seçildi, kapsam sadece sayaçlarla sınırlı tutuldu.

---

## 4.7. UI Katmanı (`PayeGames.Platformer.UI`)

### `UIManager.cs` — HUD yöneticisi
Canvas üzerindeki bir objeye eklenir. Oyun mantığına **müdahale etmez**; sadece
event dinleyip görseli günceller. Yumuşak geçişler için **DOTween** kullanır
(`Assets/Plugins/Demigiant`, UI modülü kurulu → `DOFillAmount`).

**Can barı**
- Alanlar: `playerHealth` (Inspector'dan bağlanır), `healthFillImage`
  (**Image Type = Filled** olmalı), `healthFillDuration`, `healthFillEase`.
- `PlayerHealth.OnHealthChanged` → `fillAmount` `DOFillAmount` ile hedefe yumuşatılır.

**Civata sayacı**
- Alanlar: `boltText` (`TMP_Text`), `boltPunchScale`, `boltPunchDuration`.
- `GameManager.OnCollectableChanged` → sadece `CollectableType.Bolt` filtrelenir;
  metin `SetText("{0}", total)` ile (string allocation'sız) yazılır ve RectTransform
  `DOScale` + `SetLoops(2, Yoyo)` ile büyüyüp eski boyutuna döner.
- Temel ölçek `Awake`'te saklanır; tween yarıda kesilirse ölçek bu değere geri yazılır.
- Abone olunan `GameManager` örneği alanda saklanır — `OnDisable`'da `Instance`
  getter'ı çağrılsa sahne kapanırken yeni bir GameManager doğardı.

**Ortak davranış**
- `OnEnable`: event'lere abone olur ve anlık değerleri **animasyonsuz** uygular
  (UI sonradan açılırsa `Start` yayınlarını kaçırmasın diye).
- `OnDisable`: abonelikleri bırakır, çalışan tween'leri `Kill` eder.
- Tween'ler `SetLink(gameObject)` ile objeye bağlanır; yeni olay gelirse önceki
  tween öldürülüp yenisi başlatılır (üst üste binmez).
- **Bağlantı:** tek yönlü — `PlayerHealth` ve `GameManager` UIManager'ı tanımaz.

> Kurulum: Canvas → Image (Type: Filled, Fill Method: Horizontal) → `healthFillImage`,
> Player objesi → `playerHealth`, `civataTxt` (TextMeshPro) → `boltText` alanına sürüklenir.

### `MenuManager.cs` — ana menü (MainMenu sahnesi)
- `playButton` → `SceneManager.LoadScene(gameSceneName)` (varsayılan `"Level_1"`; sahne Build Profiles'ta ekli olmalı).
- `sfxButton` / `musicButton` → `SoundSettings.IsSfxOn` / `IsMusicOn` değerini tersine çevirir,
  butonun `Image.sprite`'ını on/off sprite'ı ile değiştirir. `Start`'ta kayıtlı duruma göre ilk görsel ayarlanır.
- Buton dinleyicileri kodla (`onClick.AddListener`) bağlanır; Inspector'da OnClick doldurulmaz.

### `PauseManager.cs` — oyun içi pause paneli
- `pauseButton` → `Time.timeScale = 0`, panel açılır. `resumeButton` (Play) ve `exitButton` → panel
  kapanır, bittiğinde `timeScale = 1`. `mainMenuButton` → `timeScale = 1` + `mainMenuSceneName` yüklenir.
- Açma/kapama: DOTween Sequence ile `CanvasGroup.DOFade` + `DOScale` (`hiddenScale` ↔ 1),
  `SetUpdate(true)` (timeScale 0'da da çalışır), `SetLink(gameObject)`. Animasyon sürerken panel tıklanamaz.
- SFX/Music butonları `MenuManager` ile aynı mantık (`SoundSettings`).
- Pause sırasında `PlayerController.Update` input okumaya devam eder (fizik durur); gerekirse ileride kapatılır.

### `GameOverManager.cs` — Game Over paneli
- `PlayerHealth.OnDied`'ı dinler (oyuncudan ayrı, her zaman aktif bir objede durmalı; oyuncu ölünce kapanır).
- Ölümde: `pauseButton` (opsiyonel) kapatılır → `showDelay` sn beklenir → `timeScale = 0` →
  panel `DOFade` + `DOScale` ile açılır (`SetUpdate(true)`, `SetLink`). Animasyon bitince tıklanabilir.
- `playAgainButton` aktif sahneyi yeniden yükler; `mainMenuButton` `mainMenuSceneName`'i yükler.
  İkisi de önce `timeScale = 1` yapar.

---

## 4.8. Enemies Katmanı (`PayeGames.Platformer.Enemies`)

### `PatrolEnemy.cs` — devriye atan düşman
Düşmanın kök objesine eklenir. **Rigidbody2D kullanmaz**; hareket ve bekleme
`Update` içinde doğrudan `transform.position` ile yapılır (yerçekimi yok, düşman
zemine elle yerleştirilir).

- **Durumlar:** `Walking` → dönme sebebi bulunca `Waiting` (`waitBeforeTurn` sn,
  `IsWalking = false`) → yön çevrilir → tekrar `Walking`.
- **Dönme sebepleri** (`ShouldTurn`, sırayla; devriye noktası yok, sınırları zemin belirler):
  1. `groundCheck` (ön ayak ucu) → aşağı `Raycast`, zemin yoksa uçurum kenarı.
  2. `wallCheck` (göz hizası) → ileri `Raycast`, `groundLayer`'a çarparsa duvar.
- **Flip:** kök `localScale.x` çevrilir; kontrol noktaları child olduğu için onlarla
  birlikte öne geçer. `spriteFacesRight` sprite'ın varsayılan yönünü belirtir.
- Gizmo (seçiliyken): yeşil = zemin ışını, kırmızı = duvar ışını.
- **Bağlantı:** `AnimatorParams.IsWalking`. Oyuncuyu tanımaz; hasar için aynı objeye
  `DamageTrigger` eklenir.

### `TurretEnemy.cs` — sabit taret
Taretin kök objesine eklenir (child'lar: `turretBody`, `turretBarrel`). Hedef (Player
Transform'u, Inspector'dan bağlanır) `detectionRadius` yarıçaplı dairenin içine girince
namlu `Mathf.MoveTowardsAngle` ile Z ekseninde hedefe döner; açı farkı
`fireAngleTolerance`'ın altına inince `fireInterval` aralıklarla ateş eder.

- Mesafe taretin merkezinden (`sqrMagnitude`), nişan yönü namlu pivotundan hesaplanır.
- `barrelAngleOffset`: namlu görseli yukarı bakıyorsa -90. `targetAimOffset`: oyuncu
  pivotu ayaktaysa gövdeye nişan için kayma.
- Hedef menzil dışında / pasifse (ölüm → `SetActive(false)`) namlu başlangıç açısına döner
  (`returnToRestWhenIdle`).
- Mermiler `UnityEngine.Pool.ObjectPool<TurretProjectile>` ile havuzlanır; `OnDestroy`'da
  havuz `Dispose` edilir.
- Gizmo (seçiliyken): sarı = algılama dairesi, kırmızı = menzildeyken hedef çizgisi.

### `TurretProjectile.cs` — taret mermisi
`Bullet.prefab`'a eklenir. `[RequireComponent]`: `Rigidbody2D` (Kinematic) + `Collider2D` (trigger).
`Launch(pos, dir, speed, release)` ile konumlanır, aktifleşir ve `linearVelocity` ile ilerler.

- Oyuncuya çarparsa `PlayerHealth.TakeDamage(damageAmount)` (kalkan/knockback dahil)
  → kaybolur. `obstacleLayer`'a çarparsa veya `lifetime` dolarsa kaybolur.
- Kaybolma: havuz callback'i varsa havuza döner, yoksa `Destroy`. `isActive` bayrağı
  çift iadeyi engeller.
- `spriteAngleOffset`: mermi görseli yukarı bakıyorsa -90.

---

## 4.9. Audio Katmanı (`PayeGames.Platformer.Audio`)

### `SoundSettings.cs` — kalıcı ses ayarı (statik)
`IsSfxOn` / `IsMusicOn` PlayerPrefs'te tutulur (varsayılan açık); sahne değişse ve oyun kapansa da korunur.
Değişince `OnSfxChanged(bool)` / `OnMusicChanged(bool)` yayınlar. Yazan: `MenuManager`.
Okuyan: `SfxPlayer` (kapalıysa çalmaz), `MusicPlayer` (kapalıysa AudioSource'ları mute'lar).

### `SfxEventChannel.cs` — ScriptableObject ses kanalı
`Create > Paye Games > Audio > Sfx Event Channel` ile asset oluşturulur. Prefab'lar sahnedeki
çalara referans veremediği için ses isteyen herkes bu **asset'e** referans verir.
- Event: `OnSfxRequested(AudioClip, float volume)`. API: `Play(clip, volume = 1)`.
- Dinleyen yoksa uyarı yazar (sahnede `SfxPlayer` unutulmuşsa fark edilsin).

### `SfxPlayer.cs` — sahnedeki efekt çalar
`[RequireComponent(AudioSource)]`. Kanalı `OnEnable`/`OnDisable`'da dinler, gelen sesi
`PlayOneShot` ile çalar. AudioSource'u 2D (`spatialBlend = 0`), `playOnAwake`/`loop` kapalı yapar.
- `SoundSettings.IsSfxOn` false ise gelen istek yok sayılır.
- `masterVolume`: tüm efektlere çarpan. `pitchVariation`: art arda aynı ses tekdüze olmasın
  diye rastgele pitch kayması (0 = kapalı).

### `MusicPlayer.cs` — arka plan müzik listesi
Sahnede bir objeye eklenir; `playlist` dizisindeki müzikleri **sırayla, sonsuz döngüde** çalar.
Kanal kullanmaz; sadece `SoundSettings.OnMusicChanged`'i dinler ve kapalıyken kaynakları `mute` eder
(çalma sürer, açılınca kaldığı yerden duyulur).
- `Awake`'te kendi objesine iki 2D `AudioSource` ekler; geçişte biri kısılırken diğeri açılır
  (`crossfadeDuration`, 0 = doğrudan geçiş; kısa parçada parçanın yarısıyla sınırlanır).
- Sıradaki geçiş, parça bitmeden `fadeDuration` kadar önce başlar; null slotlar atlanır.
- Fade `Time.unscaledDeltaTime` ile ilerler (pause/`timeScale = 0` geçişi dondurmaz).
- `volume` Play Mode'da canlı değiştirilebilir. Playlist boşsa uyarı verip kendini kapatır.
- Müzik dosyaları `Load Type: Streaming` ile içe aktarılır (bellekte tamamı açılmaz).
- Sahneler arası korunmaz: sahne yeniden yüklenirse müzik baştan başlar.

---

## 5. Çağrı Haritası (kim kimi çağırıyor)

| Çağıran | Çağrılan | Ne için |
|---|---|---|
| `DamageTrigger` | `PlayerHealth.TakeDamage()` | hasar |
| `TurretProjectile` | `PlayerHealth.TakeDamage()` | mermi hasarı |
| `TurretEnemy` | `TurretProjectile.Launch()` | havuzdan mermi fırlatma |
| `PlayerHealth` | `PlayerController.ApplyKnockback()` | geri savrulma |
| `PlayerHealth` | `PlayerController.enabled = false` | ölümde input kesme |
| `PlayerAnimationController` | `PlayerController.IsGrounded` / `IsWallSliding` | animator bool'ları |
| `PlayerHealth.OnDamaged` (event) | `PlayerAnimationController.PlayHitAnimation()` | Hit trigger |
| `PlayerHealth.OnDamaged` / `OnDied` (event) | `PlayerAudio` → `SfxEventChannel.Play()` | hasar sesi |
| `Trampoline` | `PlayerController.ApplyLaunch()` | fırlatma |
| `Collectable` | `GameManager.Instance.AddCollectable()` | tür bazlı sayaç |
| `Collectable` (EnergyCore) | `PlayerHealth.Heal()` | can yenileme |
| `Collectable` (Shield) | `PlayerShield.Activate()` | kalkanı açma |
| `Collectable` | `SfxEventChannel.Play()` | toplama sesi isteği |
| `SfxEventChannel.OnSfxRequested` (event) | `SfxPlayer.HandleSfxRequested()` | sesi 2D çalma |
| `MenuManager` | `SoundSettings.IsSfxOn` / `IsMusicOn` (set) | ses aç/kapa |
| `SoundSettings.OnMusicChanged` (event) | `MusicPlayer.ApplyMute()` | müziği sustur/aç |
| `MenuManager` | `SceneManager.LoadScene()` | Play → oyun sahnesi |
| `PauseManager` | `Time.timeScale`, `SoundSettings`, `SceneManager.LoadScene()` | pause, ses, ana menüye dönüş |
| `PlayerHealth.OnDied` (event) | `GameOverManager.Show()` | Game Over paneli |
| `PlayerHealth` | `PlayerShield.TryBlockDamage()` | kalkan varsa hasarı iptal |
| `FallingPlatform` | `GetComponentInParent<PlayerController>()` | sadece oyuncu tespiti |
| `PlayerHealth.OnHealthChanged` (event) | `UIManager.HandleHealthChanged()` | can barı fill'i (DOTween) |
| `GameManager.OnCollectableChanged` (event) | `UIManager.HandleCollectableChanged()` | civata sayısı + scale punch |
| Tümü | `AnimatorParams` / `GameTags` | string'siz parametre ve tag |

---

## 6. Notlar ve Açık Uçlar

- **Asmdef yok:** `CLAUDE.md`'de `PayeGames.Platformer.asmdef` ve
  `PayeGames.Platformer.Editor.asmdef` tarif ediliyor ama projede yoklar.
  Tek asmdef `Assets/Welcome/Unity.2D.Welcome.asmdef` (şablon kalıntısı).
  `Assets/Scripts/Editor/` klasörü de henüz yok.
- **ScriptableObject config yok:** `CLAUDE.md` hareket değerlerinin SO'da tutulmasını
  istiyor; şu an hepsi `PlayerController` içinde `[SerializeField]`. İleride
  `PlayerMovementConfig` SO'suna taşınabilir.
- **Component ayrımı kısmen yapılmış:** kural `PlayerInputReader` / `PlayerMovement` /
  `PlayerAnimator` ayrımı öngörüyor; şu an input + hareket birlikte `PlayerController`'da.
  Animasyon ayrı (`PlayerAnimationController`).
- **Respawn yok** — ölümde `GameOverManager` paneli açılır, Play sahneyi baştan yükler (checkpoint yok).
- **`IsDashing`** dışa açık ama kullanan yok.
- **Kalkan UI'ı yok** — `PlayerShield.OnShieldChanged` / `RemainingTime` dinlenerek
  ekranda ikon veya süre çubuğu gösterilebilir.
- **Collectable UI'ı yok** — `GameManager.OnCollectableChanged` dinlenerek ekrana yazılacak.
- **UI'da can barı ve civata sayacı var** — kalkan ikonu ve enerji çekirdeği sayacı `UIManager`'a eklenecek.
