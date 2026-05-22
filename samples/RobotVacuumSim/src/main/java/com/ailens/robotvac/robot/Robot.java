package com.ailens.robotvac.robot;

import com.ailens.robotvac.algorithm.PathFinder;
import com.ailens.robotvac.model.Room;

import java.util.ArrayList;
import java.util.Collections;
import java.util.List;
import java.util.Random;

/**
 * Robot süpürge davranışı. Her tick'te bir kez adım atar, üzerinden geçtiği
 * hücreyi temizler ve bataryası belirli bir seviyenin altına düştüğünde
 * BFS ile en kısa yoldan şarj istasyonuna döner.
 */
public final class Robot {

    /** Bataryanın bu yüzdenin altına düşmesi şarja dönüşü tetikler. */
    public static final double LOW_BATTERY_THRESHOLD = 25.0;
    /** Her adımın batarya maliyeti. */
    public static final double STEP_COST = 0.6;
    /** Her tick şarj edilen miktar. */
    public static final double CHARGE_RATE = 1.5;
    public static final double FULL_BATTERY = 100.0;

    private final Room room;
    private final Random rng = new Random();

    private int x;
    private int y;
    private Direction facing = Direction.EAST;
    private double battery = FULL_BATTERY;

    private Mode selectedMode = Mode.AUTO;
    private Mode activeMode = Mode.AUTO;

    // Spiral durumu
    private int spiralLeg = 1;
    private int spiralStep = 0;
    private int spiralLegsAtSize = 0;

    // Şarja dönüş için planlanmış yol
    private List<int[]> plannedPath = Collections.emptyList();
    private int planIndex = 0;

    // Manuel mod komutu (bir sonraki adımda uygulanır)
    private Direction manualCommand = null;

    public Robot(Room room, int x, int y) {
        this.room = room;
        this.x = x;
        this.y = y;
        room.markCleaned(x, y);
    }

    public int x() { return x; }
    public int y() { return y; }
    public Direction facing() { return facing; }
    public double battery() { return battery; }
    public Mode selectedMode() { return selectedMode; }
    public Mode activeMode() { return activeMode; }
    public List<int[]> plannedPath() { return plannedPath; }

    public void setSelectedMode(Mode mode) {
        if (!mode.isUserSelectable()) return;
        this.selectedMode = mode;
        // Şarj/dönüş gibi dahili durumlarda değilsek aktif modu da güncelle
        if (activeMode != Mode.RETURNING_TO_CHARGE && activeMode != Mode.CHARGING) {
            this.activeMode = mode;
            resetSpiralState();
        }
    }

    public void queueManualMove(Direction dir) {
        this.manualCommand = dir;
    }

    /** Tek tick: durumu ileri al. */
    public void tick() {
        switch (activeMode) {
            case CHARGING -> stepCharge();
            case RETURNING_TO_CHARGE -> stepReturn();
            case MANUAL -> stepManual();
            case SPIRAL -> stepSpiral();
            case WALL_FOLLOW -> stepWallFollow();
            case AUTO -> stepAuto();
        }

        // Manuel mod hariç hangi durumda olursa olsun düşük batarya algılansın
        if (battery <= LOW_BATTERY_THRESHOLD
                && activeMode != Mode.RETURNING_TO_CHARGE
                && activeMode != Mode.CHARGING
                && activeMode != Mode.MANUAL) {
            engageReturnToCharge();
        }
    }

    private void engageReturnToCharge() {
        List<int[]> path = PathFinder.shortestPath(room, x, y, room.chargerX(), room.chargerY());
        if (path.size() <= 1) {
            // Zaten istasyondayız ya da yol yok
            if (x == room.chargerX() && y == room.chargerY()) {
                activeMode = Mode.CHARGING;
            }
            return;
        }
        plannedPath = path;
        planIndex = 1; // 0 mevcut konum
        activeMode = Mode.RETURNING_TO_CHARGE;
    }

    private void stepReturn() {
        if (plannedPath.isEmpty() || planIndex >= plannedPath.size()) {
            if (x == room.chargerX() && y == room.chargerY()) {
                activeMode = Mode.CHARGING;
                plannedPath = Collections.emptyList();
            } else {
                engageReturnToCharge();
            }
            return;
        }
        int[] next = plannedPath.get(planIndex);
        int dx = next[0] - x;
        int dy = next[1] - y;
        if (room.isWalkable(next[0], next[1])) {
            facing = Direction.fromDelta(dx, dy);
            moveTo(next[0], next[1]);
            planIndex++;
            if (x == room.chargerX() && y == room.chargerY()) {
                activeMode = Mode.CHARGING;
                plannedPath = Collections.emptyList();
            }
        } else {
            // Plan geçersiz oldu, yeniden hesapla
            engageReturnToCharge();
        }
    }

    private void stepCharge() {
        battery = Math.min(FULL_BATTERY, battery + CHARGE_RATE);
        if (battery >= FULL_BATTERY) {
            battery = FULL_BATTERY;
            activeMode = selectedMode;
            resetSpiralState();
        }
    }

    private void stepManual() {
        if (manualCommand == null) return;
        int nx = x + manualCommand.dx;
        int ny = y + manualCommand.dy;
        facing = manualCommand;
        manualCommand = null;
        if (room.isWalkable(nx, ny)) {
            moveTo(nx, ny);
        }
    }

    private void stepAuto() {
        // Mevcut yönde gidebiliyorsak öncelikle ileri gidelim. Eğer önümüzdeki
        // hücre temizlenmemişse ekstra teşvik. Aksi halde rastgele yön seç.
        List<Direction> options = new ArrayList<>();
        for (Direction d : Direction.values()) {
            if (room.isWalkable(x + d.dx, y + d.dy)) options.add(d);
        }
        if (options.isEmpty()) return;

        Direction choice;
        Direction forward = facing;
        if (options.contains(forward) && (rng.nextDouble() < 0.75 || !room.isCleaned(x + forward.dx, y + forward.dy))) {
            choice = forward;
        } else {
            // Kirli hücreleri tercih et
            List<Direction> dirty = new ArrayList<>();
            for (Direction d : options) {
                if (!room.isCleaned(x + d.dx, y + d.dy)) dirty.add(d);
            }
            List<Direction> pool = dirty.isEmpty() ? options : dirty;
            choice = pool.get(rng.nextInt(pool.size()));
        }
        facing = choice;
        moveTo(x + choice.dx, y + choice.dy);
    }

    private void stepSpiral() {
        if (room.isWalkable(x + facing.dx, y + facing.dy)) {
            moveTo(x + facing.dx, y + facing.dy);
            spiralStep++;
            if (spiralStep >= spiralLeg) {
                spiralStep = 0;
                facing = facing.turnRight();
                spiralLegsAtSize++;
                if (spiralLegsAtSize >= 2) {
                    spiralLegsAtSize = 0;
                    spiralLeg++;
                }
            }
        } else {
            // Engele rastladık; spirali sıfırla ve farklı bir yöne dön
            resetSpiralState();
            // Sağ-el kuralı ile etrafından dolaşmaya çalış
            for (int i = 0; i < 4; i++) {
                facing = facing.turnRight();
                if (room.isWalkable(x + facing.dx, y + facing.dy)) {
                    moveTo(x + facing.dx, y + facing.dy);
                    return;
                }
            }
        }
    }

    private void resetSpiralState() {
        spiralLeg = 1;
        spiralStep = 0;
        spiralLegsAtSize = 0;
    }

    private void stepWallFollow() {
        // Sağ-el kuralı: sağa dön, mümkünse ilerle, yoksa düz git, yoksa sola, yoksa geri.
        Direction right = facing.turnRight();
        Direction left = facing.turnLeft();
        Direction back = facing.opposite();

        if (room.isWalkable(x + right.dx, y + right.dy)) {
            facing = right;
        } else if (room.isWalkable(x + facing.dx, y + facing.dy)) {
            // facing aynı kalır
        } else if (room.isWalkable(x + left.dx, y + left.dy)) {
            facing = left;
        } else if (room.isWalkable(x + back.dx, y + back.dy)) {
            facing = back;
        } else {
            return;
        }
        moveTo(x + facing.dx, y + facing.dy);
    }

    private void moveTo(int nx, int ny) {
        x = nx;
        y = ny;
        room.markCleaned(x, y);
        battery = Math.max(0.0, battery - STEP_COST);
    }

    /** Robotu başlangıç konumuna döndürür ve durumunu sıfırlar. */
    public void resetTo(int startX, int startY) {
        this.x = startX;
        this.y = startY;
        this.facing = Direction.EAST;
        this.battery = FULL_BATTERY;
        this.activeMode = selectedMode;
        this.plannedPath = Collections.emptyList();
        this.planIndex = 0;
        this.manualCommand = null;
        resetSpiralState();
        room.markCleaned(x, y);
    }
}
