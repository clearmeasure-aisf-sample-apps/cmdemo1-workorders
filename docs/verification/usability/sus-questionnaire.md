# SUS Questionnaire (System Usability Scale)

Administer after the tasks. Read each statement aloud and ask the participant to pick 1–5:
**1 = Strongly disagree, 2 = Disagree, 3 = Neutral, 4 = Agree, 5 = Strongly agree.**
Statements 1–10, in this order:

| # | Statement | 1 | 2 | 3 | 4 | 5 |
|---|---|---|---|---|---|---|
| 1 | I think that I would like to use this system a lot. | | | | | |
| 2 | I found the system unnecessarily complex. | | | | | |
| 3 | I thought the system was easy to use. | | | | | |
| 4 | I think that I would need the support of a technical person to be able to use this system. | | | | | |
| 5 | I found that various parts of this system were very well integrated. | | | | | |
| 6 | I thought there was too much inconsistency in this system. | | | | | |
| 7 | I would imagine that most people would learn to use this system very quickly. | | | | | |
| 8 | I found the system very cumbersome to use. | | | | | |
| 9 | I felt very confident using the system. | | | | | |
| 10 | I needed to learn a lot of things before I could get going with this system. | | | | | |

## Scoring formula

```
SUS = ((sum of (answers to ODD items − 1)) + (sum of (5 − answers to EVEN items))) × 2.5
```

- Odd items (1, 3, 5, 7, 9): subtract 1 from each answer, then sum.
- Even items (2, 4, 6, 8, 10): subtract each answer from 5, then sum.
- Add the two sums and multiply by 2.5. Result ranges 0–100.

### Worked example

Answers: 4, 1, 4, 2, 4, 2, 4, 1, 4, 2

- Odd: (4−1) + (4−1) + (4−1) + (4−1) + (4−1) = 3+3+3+3+3 = 15
- Even: (5−1) + (5−2) + (5−2) + (5−1) + (5−2) = 4+3+3+4+3 = 17
- SUS = (15 + 17) × 2.5 = **80**

## Interpretation bands

| SUS score | Grade | Meaning |
|---|---|---|
| 91–100 | A+ | Excellent (best ever) |
| 80–90 | A | Excellent |
| 70–79 | B | Good |
| 60–69 | C | OK |
| 51–59 | D | Poor |
| 0–50 | F | Fail (lowest ever) |

Median SUS for commercial systems is ≈ 68; use ≥ 70 as the "pass" bar for a release and ≥ 80
as the target after remediation of top findings.
