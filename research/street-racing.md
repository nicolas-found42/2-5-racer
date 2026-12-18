# Street racing design notes

18 December 2026

**Design proposal.** Let drivers explore without a timer, spot a race from the road, opt in and finish somewhere worth visiting. Show what the finish paid and what opened next. Keep the car predictable enough that learning a shortcut matters.

## What the sources establish

- **Midnight Club 3, DUB Edition (PS2).** The navigation arrow leads to a selected race while cruising. Challenging a roaming driver earns an invitation, city events offer quick cash and club events require a suitable vehicle class. Wins unlock races, vehicles and cities. Players can adjust drift, traction and understeer while cruising. The manual teaches a handbrake tap while turning to start a drift. [Rockstar manual, PDF pages 8, 10–11 and 14–15, mirrored scan](https://www.videogamemanual.com/PS2/Midnight%20Club%203-%20DUB%20Edition%20%28USA%29.pdf#page=8)
- **Midnight Club Los Angeles, Complete Edition (Xbox 360).** Flashing headlights challenges a driver. Ordered races set a sequence of gates, while a red-light race gives a single distant landmark. Placing and opponent difficulty affect reputation, which determines when some opponents will race you. Drafting fills a visible turbo meter. [Rockstar manual, Reputation, HUD and Career Mode, PDF pages 4–7](https://media-rockstargames-com.akamaized.net/rockstargames-newsite/img/manuals/en_us/MC_LA_CE_360_CLASSICS_MANUAL_ENG.pdf#page=4)
- **Forza Horizon 3 and 4.** In 3, the player expands the festival across Australia. The [Xbox demo announcement](https://news.xbox.com/en-us/2016/09/12/test-drive-forza-horizon-3-demo-today/) describes online free roam after completing the demo events. That condition applies to the demo. In 4, [winter opens access to a lake island](https://news.xbox.com/en-us/2018/08/10/fh4_seasons_change_everything/) and cars slide on the ice.
- **Forza Horizon 5.** In Mexico, [exploration and expeditions](https://news.xbox.com/en-us/2021/11/09/forza-horizon-5-available-now/) sit alongside a choice of festival unlocks earned through accolades. Street races require the Street Scene site and Guanajuato expedition. [Forza gameplay FAQ](https://support.forza.net/hc/en-us/articles/4410404129811-Forza-Horizon-5-gameplay-FAQ). Normal steering combines several gamepad assists. A wheel bypasses the input layers. [Forza wheel guide, Steering](https://support.forza.net/hc/en-us/articles/4409761195923-FH5-Wheel-Setup-and-Tuning)
- **Juiced (PS2).** Each of eight rival crews tracks respect separately. The event calendar distinguishes races you can enter, events you can only attend and events blocked by cash or respect. The manual advises easing off the throttle into corners and accelerating out, warns that the handbrake can lock tires and encourages a test drive after modifications. [THQ manual, PDF pages 6, 10, 13 and 17, mirrored scan](https://www.videogamemanual.com/PS2/Juiced%20%28USA%29.pdf#page=10). This supports a design for event access. It leaves free roam unverified.

## Proposed tuning checks

These are experiments for an original game. The manuals and first-party pages document player actions and outcomes. They leave the steering curves, grip coefficients, opponent pace and payout formula open. The Horizon examples cover installments 3 through 5.

| Question | Trial and acceptance signal |
| --- | --- |
| Can drivers find a start without being forced into it? | Leave the garage, pass the first marker, turn back and accept. Passing the marker leaves the driver in free roam. A locked marker explains the requirement before the driver commits. Acceptance makes the first gate clear before the countdown ends. |
| Does local knowledge help? | Approach one gate by two legal streets. Both routes count once. Skipping ahead earns nothing. Reset after a miss should point at the outstanding gate without advancing progress. |
| Is a loss recoverable? | Finish third, win, then finish third again. Check one payout per finish, a visible unlock on the first win and retention of the best place after reloading. Compare the total with the cheapest unowned car to estimate how many replays a purchase takes. With one car left, verify the player can still enter a race after visiting the dealer. |
| Does a slide earn its cost? | Run a tight right turn and a broad bend at matched entry speeds. Compare a throttle lift, normal braking and a brief handbrake tap. Record heading change, wall contacts, exit speed and time to the next gate. A tap should help rotate through the tight turn. A clean line should remain competitive on the bend. |
| Is steering predictable? | Repeat a lane change at low and high speed with each supported input device. Record overshoot and time to settle after release. Tune input response separately from tire grip if only one device oscillates. |

No driving trials or builds were run for this note.
