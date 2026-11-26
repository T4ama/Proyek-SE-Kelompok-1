LABEL_TO_STATE = {
    0: "Tenang",
    1: "Ragu-Ragu",
    2: "Panik",
}


class HysteresisFilter:
    def __init__(self, initial_label: int = 0) -> None:
        self._official_label = initial_label
        self._calm_windows = 0

    def update(self, predicted_label: int, confidence: float) -> str:
        if self._official_label != 0 and predicted_label == 0 and confidence >= 0.80:
            self._calm_windows += 1
            if self._calm_windows == 3:
                self._official_label = 0
                self._calm_windows = 0
        else:
            self._calm_windows = 0

        return LABEL_TO_STATE[self._official_label]