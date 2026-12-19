# Media Carousel — Design Review

> **Status:** 🟡 Awaiting approval · **Version:** 1.2 · **Platform:** Mobile-first web

A swipeable image & video carousel for listing pages. Three presentation variants are proposed; one needs sign-off before build starts.

---

## Variants

| Variant | Best for | Navigation | Autoplay |
|---|---|---|---|
| **Dots** | Short sets (≤ 6 items) | Swipe · dot indicators | No |
| **Gallery** | Large sets, quick scanning | Swipe · thumbnail strip | No |
| **Stories** | Immersive walkthroughs | Tap edges · progress bars | 5 s / slide |

**Recommendation:** ✅ **Gallery** — listings average 14 photos, and thumbnails cut time-to-target-image by letting users jump directly.

---

## Interaction flow

```mermaid
flowchart LR
    A[Carousel in view] --> B{Input}
    B -->|Swipe > 20% or flick| C[Next / previous slide]
    B -->|Tap dot or thumb| D[Jump to slide]
    B -->|← → keys| C
    B -->|Press & hold| E[Pause stories]
    C --> F[Update counter + aria-live]
    D --> F
```

---

## Spec

| Property | Value |
|---|---|
| Aspect ratio | 4:5 portrait, 16:9 video letterboxed |
| Swipe threshold | 20% width **or** velocity > 0.5 px/ms |
| Edge resistance | 35% drag at first/last slide |
| Transition | 450 ms `cubic-bezier(.2,.8,.2,1)` |
| Reduced motion | Transitions disabled |
| Loading | First slide eager, remainder lazy + blur-up |

## Accessibility

- `role="region"` with `aria-roledescription="carousel"`
- Each slide announced as *"n of N"*
- Counter is `aria-live="polite"`
- Full keyboard support: `←` `→` `Home` `End`
- Touch targets ≥ 44 × 44 pt
- Respects `prefers-reduced-motion` and `prefers-color-scheme`

---

## Reviewer checklist

- [ ] Swipe feels natural (slow drag **and** quick flick)
- [ ] Variant chosen
- [ ] Captions legible on brightest slide
- [ ] Works in dark mode
- [ ] Video slide clearly distinguishable from photos

## Open questions

1. Should **Stories** loop back to the first slide, or stop at the end?
2. Do we need pinch-to-zoom in v1, or defer to the fullscreen viewer?
3. Analytics: track per-slide dwell time?

---

## Decision

| Reviewer | Role | Decision |
|---|---|---|
| _You_ | Design lead | ⬜ Approve · ⬜ Request changes |
| — | Engineering | ⬜ Approve · ⬜ Request changes |
| — | Product | ⬜ Approve · ⬜ Request changes |

> 💡 Open `media-carousel.html` for the interactive prototype — swipe, switch variants, tick the checklist and hit **Approve**.
