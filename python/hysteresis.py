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
    confirm_walking_look: bool = True
    panic_turns: int = 3
    recover_hesitation: bool = True
    calm_windows_after_hesitation: int = 2


ORIGINAL_CONFIG = HysteresisConfig(
    hesitation_speed=0.65, hesitation_omega=55.0, hesitation_turns=2,
    hesitation_confidence=0.85, hesitation_windows=3, panic_turns=3,
    recover_hesitation=False, confirm_walking_look=False,
    calm_windows_after_hesitation=3,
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
        self._walking_look_only = False
        self._look_confirmed = False
        self._repeated_windows = 0
        self._calm_recovery_count = 0

    def update(
        self,
        predicted_label: int, #kelas yang di prediksi
        confidence: float, #tingkat keyakinan prediksi
        v: float | None = None, #kecepatan horizontal
        omega: float | None = None, #laju perubahan sudut pandang
        c_count: int = 0, #jumlah benturan
        r_count: int = 0, #jumlah putar balik pandangan horizontal
        hesitation_look: bool | None = None,  # CSV dan klien lama tidak menyimpan pola sapuan.
    ) -> str:
        if (
            (self._official_label == 2 or (self._official_label == 1 and self.config.recover_hesitation))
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

        required_windows = self.config.calm_windows_after_hesitation if self._official_label == 1 else 3
        qualifies = predicted_label == 0 and confidence >= 0.80
        if predicted_label == 1:
            required_windows = self.config.hesitation_windows
            repeated = c_count >= 2 or r_count >= self.config.hesitation_turns
            qualifies = confidence >= self.config.hesitation_confidence and (
                (v is not None and v < self.config.hesitation_speed
                 and omega is not None and omega >= self.config.hesitation_omega)
                or repeated
            )
            # Beri satu jendela tambahan untuk perubahan orientasi selama gerak maju.
            if self._candidate_label != 1:
                self._walking_look_only = True
                self._look_confirmed = False
                self._repeated_windows = 0
            self._look_confirmed |= hesitation_look is True
            self._repeated_windows = self._repeated_windows + 1 if repeated else 0
            if repeated or v is None or v < ORIGINAL_CONFIG.hesitation_speed:
                self._walking_look_only = False
            if self.config.confirm_walking_look and self._official_label == 0 and self._walking_look_only:
                required_windows += 1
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

        # Satu pola lengkap cukup untuk rangkaian ini. C/R tetap jalur mandiri.
        if (predicted_label == 1 and hesitation_look is not None
                and not self._look_confirmed and self._repeated_windows < required_windows):
            return LABEL_TO_STATE[self._official_label]

        if self._candidate_count >= required_windows:
            self._official_label = predicted_label
            self.interrupt()

        return LABEL_TO_STATE[self._official_label]
