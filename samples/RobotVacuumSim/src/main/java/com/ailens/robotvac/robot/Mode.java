package com.ailens.robotvac.robot;

/**
 * Robot süpürgenin çalışma modları. RETURNING_TO_CHARGE ve CHARGING
 * dahili durumlardır; kullanıcı arayüzünden seçilen modlar
 * AUTO, SPIRAL, WALL_FOLLOW ve MANUAL'dir.
 */
public enum Mode {
    AUTO("Otomatik"),
    SPIRAL("Spiral"),
    WALL_FOLLOW("Duvar Takip"),
    MANUAL("Manuel"),
    RETURNING_TO_CHARGE("Şarja Dönüyor"),
    CHARGING("Şarj Oluyor");

    private final String label;

    Mode(String label) {
        this.label = label;
    }

    public String label() {
        return label;
    }

    public boolean isUserSelectable() {
        return this == AUTO || this == SPIRAL || this == WALL_FOLLOW || this == MANUAL;
    }
}
