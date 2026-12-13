# Foxy Jumpscare

[Русский](#русский) · [English](#english)

## Русский

Фокси из Five Nights at Freddy’s внезапно появляется поверх окон со звуком. Программа работает в трее Windows и каждую секунду проверяет заданный шанс.

**[Скачать для Windows](https://github.com/Porta1Punk/foxy-jumpscare/releases/latest/download/Foxy-Jumpscare.exe)** · Один EXE без установки · .NET Framework 4.8+

![Настройки Foxy Jumpscare с регулировкой громкости, шанса и автозапуска](docs/settings.png)

### Как пользоваться

1. Запустите EXE и нажмите на лису в трее рядом с часами. Если значок скрыт, раскройте меню значков.
2. Установите громкость и шанс. По умолчанию это 20% и 1 из 100 000 в секунду. Кнопка **Проверить** сразу покажет скример со звуком.
3. Включите скример и сверните окно в трей. Для автозапуска включите **Запускать при входе в Windows**.

По умолчанию выбран режим **Авто**. Если интерфейс Windows на русском, программа откроется на русском. Для всех остальных языков Windows она выберет английский. В разделе **Язык** можно выбрать **Русский** или **English** вручную без перезапуска.

Настройки сохраняются автоматически. Правый щелчок по лисе открывает меню, где можно выключить скример или выйти из программы.

<details>
<summary>Сборка из исходников</summary>

Понадобятся .NET SDK 8 и .NET Framework 4.8 Developer Pack. Выполните в корне проекта `dotnet build src/Foxy.csproj -c Release`. Готовый EXE появится в `src/bin/Release/net48`.

</details>

## English

Foxy from Five Nights at Freddy’s suddenly appears over your windows with a jumpscare sound. The app runs in the Windows system tray and checks once per second whether to play a jumpscare.

**[Download for Windows](https://github.com/Porta1Punk/foxy-jumpscare/releases/latest/download/Foxy-Jumpscare.exe)** · Single EXE, no installation required · .NET Framework 4.8+

![Foxy Jumpscare settings showing volume, chance, startup, and language](docs/settings-en.png)

### How to use

1. Run the EXE and click the fox in the system tray next to the clock. If you don’t see it, open the hidden icons menu.
2. Set the volume and chance. The defaults are 20% and 1 in 100,000 per second. **Preview** immediately plays a jumpscare with sound.
3. Turn on jumpscares and minimize the window to the tray. To launch the app automatically, enable **Start when I sign in to Windows**.

**Auto** is selected by default. The app uses Russian if your Windows display language is Russian and English for all other display languages. Under **Language**, select **Русский** or **English** to switch instantly without restarting.

Settings are saved automatically. Right-click the fox to turn off jumpscares or exit the app.

<details>
<summary>Build from source</summary>

Install the .NET 8 SDK and .NET Framework 4.8 Developer Pack. Run `dotnet build src/Foxy.csproj -c Release` from the project root. The EXE will be in `src/bin/Release/net48`.

</details>
