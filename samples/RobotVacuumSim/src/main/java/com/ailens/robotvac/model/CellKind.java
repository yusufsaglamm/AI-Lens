package com.ailens.robotvac.model;

/** Bir hücrenin temsil ettiği nesne türü. Zemin temizlik durumu ayrıca tutulur. */
public enum CellKind {
    FLOOR,
    WALL,
    SOFA,
    VASE,
    TABLE,
    CHARGER;

    public boolean isWalkable() {
        return this == FLOOR || this == CHARGER;
    }

    public boolean isObstacle() {
        return !isWalkable();
    }
}
