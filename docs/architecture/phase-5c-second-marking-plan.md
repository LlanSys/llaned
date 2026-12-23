# Plan: Phase 5c Second Marking

## Context

Phase 5 has a moderator check a sample of the marks ([review.md](review.md)). Some exams need more: another lecturer
marks the scripts independently and the two results are compared. This is called double-blind marking. Phase 5c adds it
as an optional step before moderation.

```
First marks approved ─► second marker marks blind ─► close: average stands ───────────► moderation
                                                  └► far apart: agree, or third marker ─┘
```

## Decisions

| Decision | Choice |
|---|---|
| When it applies | Chosen per exam by the Lead, off by default, so CATs are not slowed down |
| Which scripts | Every script, or a sample drawn like the moderation sample (10%, at least 5, across the bands of marks) |
| Blind | The second marker sees no first marks and no AI suggestions for a script until they finish it, in Review, its history, Grading and offline copies |
| Close totals | Within 5% of the exam's maximum (the Lead can change the limit, 0 to 50%): the average stands |
| Far apart | One marker suggests marks with a reason and the other accepts. If they cannot agree, a third marker decides, with a reason |
| Separation | First, second and third markers of a batch can never moderate it. Whoever helped with the first marks cannot be second or third marker |
| Records | Both original marks are kept, with the totals and reason in the batch's history |
| Offline | Online only for now |

## Design

- The choice lives on `BatchReview`. Saving it changes the exam's other batches still before moderation, and a new batch
  of the exam copies the latest choice.
- A new batch status, `InSecondMarking`, sits between Reviewing and InModeration. Marks are locked, and the last script to
  settle moves the batch to moderation.
- `SecondMarking` holds one script's second marking with a `SecondMark` per answer (first, second, suggested and settled).
  Settled marks are written per answer, so the student's question marks always add up to the total.
- Grading must not depend on Review, so it asks `IGradeBlinding` which batches to hide, and Review implements it.

## Not in this phase

Second marking offline, external examiners, hiding the student's name from markers, and reports comparing markers.
