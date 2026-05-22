package com.ailens.robotvac.ui;

import com.ailens.robotvac.model.CellKind;
import com.ailens.robotvac.model.Room;
import com.ailens.robotvac.model.RoomFactory;
import com.ailens.robotvac.robot.Direction;
import com.ailens.robotvac.robot.Mode;
import com.ailens.robotvac.robot.Robot;

import javax.swing.JPanel;
import javax.swing.Timer;
import java.awt.BasicStroke;
import java.awt.Color;
import java.awt.Dimension;
import java.awt.Graphics;
import java.awt.Graphics2D;
import java.awt.RenderingHints;
import java.awt.event.ActionEvent;
import java.awt.event.ActionListener;
import java.awt.event.KeyAdapter;
import java.awt.event.KeyEvent;
import java.util.List;
import java.util.function.Consumer;

/** Oda + robotu çizen ve animasyon timer'ını yöneten panel. */
public final class SimulationPanel extends JPanel {

    public static final int CELL_PX = 26;
    public static final int ROOM_COLS = 30;
    public static final int ROOM_ROWS = 22;

    private static final Color C_BG = new Color(0xF5F5F5);
    private static final Color C_DIRTY = new Color(0xE4D7A8);
    private static final Color C_CLEAN = new Color(0xFFFFFF);
    private static final Color C_GRID = new Color(0xE0E0E0);
    private static final Color C_WALL = new Color(0x444444);
    private static final Color C_SOFA = new Color(0x6B8E23);
    private static final Color C_TABLE = new Color(0x8B5A2B);
    private static final Color C_VASE = new Color(0xC44569);
    private static final Color C_CHARGER = new Color(0x27AE60);
    private static final Color C_ROBOT = new Color(0x2C3E50);
    private static final Color C_ROBOT_DIR = new Color(0xF1C40F);
    private static final Color C_PATH = new Color(0x3498DB, true);

    private final Room room;
    private final Robot robot;
    private final int startX;
    private final int startY;
    private final Timer timer;

    private int ticks = 0;
    private Consumer<SimulationPanel> onTick;

    public SimulationPanel() {
        this.room = RoomFactory.livingRoom(ROOM_COLS, ROOM_ROWS);
        // Robot şarj istasyonunun yanından başlasın (boş bir hücre)
        this.startX = room.chargerX() + 1;
        this.startY = room.chargerY();
        this.robot = new Robot(room, startX, startY);

        setPreferredSize(new Dimension(ROOM_COLS * CELL_PX, ROOM_ROWS * CELL_PX));
        setBackground(C_BG);
        setFocusable(true);

        timer = new Timer(120, new ActionListener() {
            @Override
            public void actionPerformed(ActionEvent e) {
                robot.tick();
                ticks++;
                repaint();
                if (onTick != null) onTick.accept(SimulationPanel.this);
            }
        });

        addKeyListener(new KeyAdapter() {
            @Override
            public void keyPressed(KeyEvent e) {
                Direction d = switch (e.getKeyCode()) {
                    case KeyEvent.VK_UP, KeyEvent.VK_W -> Direction.NORTH;
                    case KeyEvent.VK_DOWN, KeyEvent.VK_S -> Direction.SOUTH;
                    case KeyEvent.VK_LEFT, KeyEvent.VK_A -> Direction.WEST;
                    case KeyEvent.VK_RIGHT, KeyEvent.VK_D -> Direction.EAST;
                    default -> null;
                };
                if (d != null && robot.activeMode() == Mode.MANUAL) {
                    robot.queueManualMove(d);
                    // Manuel modda tick aralığında bekliyorsa hemen uygula
                    if (!timer.isRunning()) {
                        robot.tick();
                        repaint();
                        if (onTick != null) onTick.accept(SimulationPanel.this);
                    }
                }
            }
        });
    }

    public Room room() { return room; }
    public Robot robot() { return robot; }

    public boolean isRunning() { return timer.isRunning(); }

    public void start() {
        timer.start();
        requestFocusInWindow();
    }

    public void pause() {
        timer.stop();
    }

    public void toggleRunning() {
        if (timer.isRunning()) pause(); else start();
    }

    public void setTickDelayMs(int ms) {
        timer.setDelay(Math.max(10, ms));
    }

    public int tickDelayMs() {
        return timer.getDelay();
    }

    public void setOnTick(Consumer<SimulationPanel> callback) {
        this.onTick = callback;
    }

    public int ticks() { return ticks; }

    public void resetAll() {
        room.resetDirt();
        robot.resetTo(startX, startY);
        ticks = 0;
        repaint();
        if (onTick != null) onTick.accept(this);
    }

    @Override
    protected void paintComponent(Graphics g) {
        super.paintComponent(g);
        Graphics2D g2 = (Graphics2D) g.create();
        g2.setRenderingHint(RenderingHints.KEY_ANTIALIASING, RenderingHints.VALUE_ANTIALIAS_ON);
        try {
            drawCells(g2);
            drawPath(g2);
            drawRobot(g2);
        } finally {
            g2.dispose();
        }
    }

    private void drawCells(Graphics2D g2) {
        for (int x = 0; x < room.cols(); x++) {
            for (int y = 0; y < room.rows(); y++) {
                CellKind kind = room.kindAt(x, y);
                int px = x * CELL_PX;
                int py = y * CELL_PX;
                switch (kind) {
                    case FLOOR -> {
                        g2.setColor(room.isCleaned(x, y) ? C_CLEAN : C_DIRTY);
                        g2.fillRect(px, py, CELL_PX, CELL_PX);
                    }
                    case WALL -> {
                        g2.setColor(C_WALL);
                        g2.fillRect(px, py, CELL_PX, CELL_PX);
                    }
                    case SOFA -> {
                        g2.setColor(C_SOFA);
                        g2.fillRoundRect(px + 1, py + 1, CELL_PX - 2, CELL_PX - 2, 8, 8);
                    }
                    case TABLE -> {
                        g2.setColor(C_TABLE);
                        g2.fillRoundRect(px + 2, py + 2, CELL_PX - 4, CELL_PX - 4, 4, 4);
                    }
                    case VASE -> {
                        g2.setColor(C_DIRTY);
                        g2.fillRect(px, py, CELL_PX, CELL_PX);
                        g2.setColor(C_VASE);
                        int r = CELL_PX - 10;
                        g2.fillOval(px + 5, py + 5, r, r);
                    }
                    case CHARGER -> {
                        g2.setColor(C_CHARGER);
                        g2.fillRect(px + 2, py + 2, CELL_PX - 4, CELL_PX - 4);
                        g2.setColor(Color.WHITE);
                        g2.drawString("\u26A1", px + CELL_PX / 2 - 5, py + CELL_PX / 2 + 5);
                    }
                }
                g2.setColor(C_GRID);
                g2.drawRect(px, py, CELL_PX, CELL_PX);
            }
        }
    }

    private void drawPath(Graphics2D g2) {
        if (robot.activeMode() != Mode.RETURNING_TO_CHARGE) return;
        List<int[]> path = robot.plannedPath();
        if (path == null || path.size() < 2) return;
        g2.setColor(C_PATH);
        g2.setStroke(new BasicStroke(3f));
        for (int i = 0; i < path.size() - 1; i++) {
            int[] a = path.get(i);
            int[] b = path.get(i + 1);
            int ax = a[0] * CELL_PX + CELL_PX / 2;
            int ay = a[1] * CELL_PX + CELL_PX / 2;
            int bx = b[0] * CELL_PX + CELL_PX / 2;
            int by = b[1] * CELL_PX + CELL_PX / 2;
            g2.drawLine(ax, ay, bx, by);
        }
    }

    private void drawRobot(Graphics2D g2) {
        int px = robot.x() * CELL_PX;
        int py = robot.y() * CELL_PX;
        g2.setColor(C_ROBOT);
        g2.fillOval(px + 3, py + 3, CELL_PX - 6, CELL_PX - 6);

        // yön göstergesi
        Direction d = robot.facing();
        int cx = px + CELL_PX / 2;
        int cy = py + CELL_PX / 2;
        int tx = cx + d.dx * (CELL_PX / 2 - 4);
        int ty = cy + d.dy * (CELL_PX / 2 - 4);
        g2.setColor(C_ROBOT_DIR);
        g2.setStroke(new BasicStroke(3f));
        g2.drawLine(cx, cy, tx, ty);
    }
}
