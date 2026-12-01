# Satisfaction Metric
## Description
4 variations of satisfaction metric found. 3 possible commutes outlined, which were then used to determine the best current metric.

## Emoji Mapping Variations

### Variation 1
| Satisfaction | Emoji | Meaning |
|---|---|---|
| 0.00 – 0.20 | 😠 | Very dissatisfied |
| 0.21 – 0.30 | 🙁 | Dissatisfied |
| 0.31 – 0.40 | 😐 | Neutral |
| 0.41 – 0.60 | 🙂 | Satisfied |
| 0.61 – 1.00 | 😄 | Very satisfied |

### Variation 2
| Satisfaction | Emoji | Meaning |
|---|---|---|
| 0.00 – 0.10 | 😠 | Very dissatisfied |
| 0.11 – 0.20 | 🙁 | Dissatisfied |
| 0.21 – 0.40 | 😐 | Neutral |
| 0.41 – 0.50 | 🙂 | Satisfied |
| 0.51 – 1.00 | 😄 | Very satisfied |

### Variation 3
| Satisfaction | Emoji | Meaning |
|---|---|---|
| 0.00 – 0.10 | 😠 | Very dissatisfied |
| 0.11 – 0.20 | 🙁 | Dissatisfied |
| 0.21 – 0.30 | 😐 | Neutral |
| 0.31 – 0.40 | 🙂 | Satisfied |
| 0.41 – 1.00 | 😄 | Very satisfied |

### Variation 4
| Satisfaction | Emoji | Meaning |
|---|---|---|
| 0.00 – 0.05 | 😠 | Very dissatisfied |
| 0.06 – 0.15 | 🙁 | Dissatisfied |
| 0.16 – 0.20 | 😐 | Neutral |
| 0.21 – 0.40 | 🙂 | Satisfied |
| 0.41 – 1.00 | 😄 | Very satisfied |

## Commute Options
Commute 1: Includes 3 bus stops, serves 6 residents
![Orange bus line from green and white house(s) to green and white destinations](../imgs/OrangeCommute.png)

Commute 2: Includes 4 bus stops, serves 15 residents
![Blue bus line from blue and yellow house(s) to blue and yellow destinations](../imgs/BlueCommute.png)

Commute 3: Includes 2 bus stops, serves 7 residents
![Green bus line from red house(s) to red destination](../imgs/GreenCommute.png)

## Testing Results
| Commute | Variation | Result |
|---|---|---|
| 1 | 1 | White houses were dissatisfied when probability was <50%. For green houses, probability was between 50%-80%; 50%-60% probability had neutral satisfaction, 70%-80% were satisfied. Relatively low satisfaction, possibly as a result of the number of stops on the route. |
| 1 | 2 | Houses remain neutral for wide ranges of probability, from <40% probability to >70% probability. Still relatively low satisfaction, which may be due to higher disutility score involving more bus stops on route. |
| 1 | 3 | Houses see a variety of very satisfied/satisfied/neutral satisfaction levels. Dissatisfied or very dissatisfied exists for a few houses, but is not dominant. Very satisfied seems to correspond to high probability. |
| 2 | 1 | One yellow house, closest to destination, had probability of ~23% and was very dissatisfied. Blue houses were mostly neutral with probabilities ranging from 50%-70%. Lower satisfactions most likely attributable to high number of stops on route. |
| 2 | 2 | Majority houses are neutral, 2 out of the 14 residents are very dissatisfied. Indicates that, even with wider range for "very satisfied," more bus stops on a route lead to lower satisfaction. |
| 2 | 3 | Higher amounts of "very satisfied" residents. Rare to see dissatisfied or very dissatisfied, but still possible given the disutility score. Satisfaction level seems to match probability percentage, generally. |
| 3 | 1 | Satisfaction was neutral for all red houses except for one house with probability of 76%, which was satisfied. Route only contains two bus stops and leads directly to the destination. |
| 3 | 2 | Majority of houses are neutral, even though line is directly leading to destination and route only consists of two bus stops. |
| 3 | 3 | Residents range from satisfied to very satisfied, which corresponds to the simplicity/directness of the route and probability percentages|
| 1 | 4 | All residents are satisfied, no residents are dissatisfied or neutral. Probability percentages range from 38%-71% percent, indicating that this metric may be too liberal in higher satisfaction weights. |
| 2 | 4 | Every resident apart from one, which is neutral, is satisfied. None of the residents are very satisfied, dissatisfied, or very dissatisfied, even though probability percentages are quite low for a few houses. |
| 3 | 4 | Every resident is satisfied. |


## Conclusions
Variation 1: If making residents "very satisfied" is needed as a challenge for the players, this metric works well. Houses are mostly neutral at this point, and the test commutes show no "very satisfied" houses, with only a limited amount of houses being satisfied.

Variation 2: All but a few of the houses stay neutral. Not seeing many houses on either end of the spectrum (very dissatisfied or very satisfied). Most seem to be staying center.

Variation 3: Allows residents to become very satisfied, while also allowing for the occasional "very dissatisfied" or "dissatisfied" resident. Most residents in the tested commutes ranged from neutral to very satisfied with a few exceptions.

Variation 4: Almost every resident was satisfied, but no residents were "very dissatisfied," "dissatisfied," or "very satisfied." Rarely was a resident neutral. Difficult to get an extremely high or extremely low satisfaction level.

Main conclusion: Variation 3 seems to be the best. It displays a wide range of resident satisfaction values, with extreme levels (very dissatisfied, very satisfied) occasionally mixed in with neutral, satisfied, and dissatisfied levels. Levels also correspond with probability percentages, walking distance, number of bus stops, etc.