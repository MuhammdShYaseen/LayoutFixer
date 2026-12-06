\# LayoutFixer



A small Windows tray app that fixes text typed in the wrong keyboard layout (Arabic ⇄ English).

Type `lvpfh` and it becomes `مرحبا`; type `اثممخ` and it becomes `hello` — then the layout is switched for you.



\## How it works

\- When a word ends (Space / Enter) it is checked against English and Arabic word lists.

&#x20; If it is not a word in the current layout but the same keys form a word in the other one,

&#x20; it is erased, retyped correctly, and the layout is switched.

\- \*\*Pause/Break\*\* flips the current (or last) word by hand. Pressing it right after a wrong

&#x20; auto-fix undoes it and remembers the word in `ignore.txt`, so it is never flipped again.



\## Files next to the exe

| File | Purpose |

|---|---|

| `dict\\en.txt`, `dict\\ar.txt` | Word lists (downloaded automatically if missing) |

| `exclude.txt` | Apps to ignore (process names, one per line) — IDEs and terminals by default |

| `ignore.txt` | Words you told it never to flip |



\## Requirements

\- Windows 10/11 with the \*\*English (US)\*\* and \*\*Arabic (101)\*\* keyboard layouts.

\- Apps running as administrator are only covered if LayoutFixer also runs as administrator.



\## Install

Download the installer or the portable zip from \[Releases](../../releases).



\## Credits

Word lists: \[hermitdave/FrequencyWords](https://github.com/hermitdave/FrequencyWords) (built from OpenSubtitles 2018),

licensed under \[CC-BY-SA-4.0](https://creativecommons.org/licenses/by-sa/4.0/).

