LABEL_TO_STATE = {
    0: "Tenang",
    1: "Ragu-Ragu",
    2: "Panik",
}


class HysteresisFilter:
    def __init__(self, initial_label: int = 0) -> None:
        self._official_label = initial_label
        self._candidate_label: int | None = None
        self._candidate_count = 0

    def update(
        self,
        predicted_label: int, #kelas yang di prediksi
        confidence: float, #tingkat keyakinan prediksi
        v: float | None = None, #kecepatan horizontal
        omega: float = 0.0, #laju perubahan sudut pandang
        c_count: int = 0, #jumlah benturan
        r_count: int = 0, #jumlah rotasi (puter kamera)
    ) -> str:
        qualifies = predicted_label == 0 and confidence >= 0.80
        if predicted_label == 1:
            qualifies = confidence >= 0.85 and (
                (v is not None and v < 0.65 and omega >= 55.0)
                or c_count >= 2
                or r_count >= 2
            )

        if not qualifies or predicted_label == self._official_label:
            self._candidate_label = None
            self._candidate_count = 0
        elif predicted_label == self._candidate_label:
            self._candidate_count += 1
        else:
            self._candidate_label = predicted_label
            self._candidate_count = 1

        if self._candidate_count == 3:
            self._official_label = predicted_label
            self._candidate_label = None
            self._candidate_count = 0

        return LABEL_TO_STATE[self._official_label]
