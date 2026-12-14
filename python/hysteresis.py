from dataclasses import dataclass


LABEL_TO_STATE = {
    0: "Tenang",
    1: "Ragu-Ragu",
    2: "Panik",
}


@dataclass(frozen=True)
class HysteresisConfig:
    hesitation_speed: float = 2.2
    hesitation_omega: float = 45.0
    hesitation_turns: int = 2
    hesitation_confidence: float = 0.80
    hesitation_windows: int = 3
    panic_turns: int = 3


ORIGINAL_CONFIG = HysteresisConfig(
    hesitation_speed=0.65, hesitation_omega=55.0, hesitation_turns=2,
    hesitation_confidence=0.85, hesitation_windows=3, panic_turns=3,
)


class HysteresisFilter:
    def __init__(self, initial_label: int = 0, config: HysteresisConfig = HysteresisConfig()) -> None:
        self.config = config
        self._official_label = initial_label
        self.interrupt()

    def interrupt(self) -> None:
        """Putuskan rangkaian jendela tanpa mengubah status resmi."""
        self._candidate_label: int | None = None
        self._candidate_count = 0
        self._calm_recovery_count = 0

    def update(
        self,
        predicted_label: int, #kelas yang di prediksi
        confidence: float, #tingkat keyakinan prediksi
        v: float | None = None, #kecepatan horizontal
        omega: float | None = None, #laju perubahan sudut pandang
        c_count: int = 0, #jumlah benturan
        r_count: int = 0, #jumlah putar balik pandangan horizontal
    ) -> str:
        if (
            self._official_label == 2
            and v is not None and v < 0.5
            and omega is not None and omega < 45.0
        ):
            self._calm_recovery_count += 1
            if self._calm_recovery_count == 4:  # Sekitar 2 detik pada interval 0,5 detik.
                self._official_label = 0
                self.interrupt()
                return LABEL_TO_STATE[self._official_label]
        else:
            self._calm_recovery_count = 0

        required_windows = 3
        qualifies = predicted_label == 0 and confidence >= 0.80
        if predicted_label == 1:
            required_windows = self.config.hesitation_windows
            qualifies = confidence >= self.config.hesitation_confidence and (
                (v is not None and v < self.config.hesitation_speed
                 and omega is not None and omega >= self.config.hesitation_omega)
                or c_count >= 2
                or r_count >= self.config.hesitation_turns
            )
        elif predicted_label == 2:
            required_windows = 4
            panic_indicators = (
                v is not None and v >= 2.2,
                omega is not None and omega >= 120.0,
                c_count >= 2,
                r_count >= self.config.panic_turns,
            )
            qualifies = confidence >= 0.90 and sum(panic_indicators) >= 2

        if not qualifies or predicted_label == self._official_label:
            self._candidate_label = None
            self._candidate_count = 0
        elif predicted_label == self._candidate_label:
            self._candidate_count += 1
        else:
            self._candidate_label = predicted_label
            self._candidate_count = 1

        if self._candidate_count == required_windows:
            self._official_label = predicted_label
            self.interrupt()

        return LABEL_TO_STATE[self._official_label]
