package com.ailens.robotvac.model;

import java.util.ArrayList;
import java.util.List;

/**
 * Sabit boyutlu hücre tabanlı oda. Engelleri (koltuk, vazo, masa, duvar),
 * şarj istasyonunu ve her hücrenin temizlik durumunu tutar.
 */
public final class Room {

    private final int cols;
    private final int rows;
    private final CellKind[][] cells;
    private final boolean[][] cleaned;
    private int chargerX;
    private int chargerY;

    public Room(int cols, int rows) {
        this.cols = cols;
        this.rows = rows;
        this.cells = new CellKind[cols][rows];
        this.cleaned = new boolean[cols][rows];
        for (int x = 0; x < cols; x++) {
            for (int y = 0; y < rows; y++) {
                cells[x][y] = CellKind.FLOOR;
            }
        }
    }

    public int cols() { return cols; }
    public int rows() { return rows; }
    public int chargerX() { return chargerX; }
    public int chargerY() { return chargerY; }

    public boolean inBounds(int x, int y) {
        return x >= 0 && y >= 0 && x < cols && y < rows;
    }

    public CellKind kindAt(int x, int y) {
        if (!inBounds(x, y)) return CellKind.WALL;
        return cells[x][y];
    }

    public boolean isWalkable(int x, int y) {
        return inBounds(x, y) && cells[x][y].isWalkable();
    }

    public boolean isCleaned(int x, int y) {
        return inBounds(x, y) && cleaned[x][y];
    }

    public void markCleaned(int x, int y) {
        if (inBounds(x, y) && cells[x][y] == CellKind.FLOOR) {
            cleaned[x][y] = true;
        }
    }

    public void setKind(int x, int y, CellKind kind) {
        if (!inBounds(x, y)) return;
        cells[x][y] = kind;
        if (kind == CellKind.CHARGER) {
            chargerX = x;
            chargerY = y;
        }
    }

    public void fillRect(int x0, int y0, int w, int h, CellKind kind) {
        for (int x = x0; x < x0 + w; x++) {
            for (int y = y0; y < y0 + h; y++) {
                setKind(x, y, kind);
            }
        }
    }

    /** Hücredeki tüm temizlik durumlarını sıfırlar (engel olmayanlar kirli olur). */
    public void resetDirt() {
        for (int x = 0; x < cols; x++) {
            for (int y = 0; y < rows; y++) {
                cleaned[x][y] = false;
            }
        }
    }

    /** Engel olmayan hücreleri sayar. */
    public int floorCellCount() {
        int n = 0;
        for (int x = 0; x < cols; x++) {
            for (int y = 0; y < rows; y++) {
                if (cells[x][y] == CellKind.FLOOR) n++;
            }
        }
        return n;
    }

    public int cleanedCellCount() {
        int n = 0;
        for (int x = 0; x < cols; x++) {
            for (int y = 0; y < rows; y++) {
                if (cleaned[x][y] && cells[x][y] == CellKind.FLOOR) n++;
            }
        }
        return n;
    }

    public double cleanRatio() {
        int total = floorCellCount();
        return total == 0 ? 1.0 : (double) cleanedCellCount() / total;
    }

    public List<int[]> walkableNeighbors(int x, int y) {
        List<int[]> result = new ArrayList<>(4);
        int[][] dirs = {{0, -1}, {1, 0}, {0, 1}, {-1, 0}};
        for (int[] d : dirs) {
            int nx = x + d[0];
            int ny = y + d[1];
            if (isWalkable(nx, ny)) {
                result.add(new int[]{nx, ny});
            }
        }
        return result;
    }
}
