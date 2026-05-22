package com.ailens.robotvac.ui;

import com.ailens.robotvac.robot.Mode;
import com.ailens.robotvac.robot.Robot;

import javax.swing.BorderFactory;
import javax.swing.Box;
import javax.swing.BoxLayout;
import javax.swing.DefaultComboBoxModel;
import javax.swing.JButton;
import javax.swing.JComboBox;
import javax.swing.JLabel;
import javax.swing.JPanel;
import javax.swing.JProgressBar;
import javax.swing.JSeparator;
import javax.swing.JSlider;
import java.awt.Color;
import java.awt.Component;
import java.awt.Dimension;
import java.awt.Font;

/** Sağ taraftaki kontrol paneli: modlar, hız, durum göstergeleri, butonlar. */
public final class ControlPanel extends JPanel {

    private final SimulationPanel sim;
    private final JComboBox<Mode> modeCombo;
    private final JButton startPauseBtn;
    private final JButton resetBtn;
    private final JSlider speedSlider;
    private final JProgressBar batteryBar;
    private final JProgressBar cleanBar;
    private final JLabel activeModeLabel;
    private final JLabel positionLabel;
    private final JLabel ticksLabel;

    public ControlPanel(SimulationPanel sim) {
        this.sim = sim;
        setLayout(new BoxLayout(this, BoxLayout.Y_AXIS));
        setBorder(BorderFactory.createEmptyBorder(12, 12, 12, 12));
        setPreferredSize(new Dimension(260, 0));
        setBackground(new Color(0xFAFAFA));

        JLabel title = new JLabel("Robot Süpürge");
        title.setFont(title.getFont().deriveFont(Font.BOLD, 18f));
        title.setAlignmentX(Component.LEFT_ALIGNMENT);
        add(title);
        add(Box.createVerticalStrut(4));
        JLabel subtitle = new JLabel("Simülasyon Kontrolleri");
        subtitle.setForeground(new Color(0x666666));
        subtitle.setAlignmentX(Component.LEFT_ALIGNMENT);
        add(subtitle);
        add(Box.createVerticalStrut(12));
        add(separator());

        add(sectionLabel("Mod"));
        Mode[] selectable = new Mode[]{Mode.AUTO, Mode.SPIRAL, Mode.WALL_FOLLOW, Mode.MANUAL};
        modeCombo = new JComboBox<>(new DefaultComboBoxModel<>(selectable));
        modeCombo.setRenderer(new javax.swing.DefaultListCellRenderer() {
            @Override
            public Component getListCellRendererComponent(javax.swing.JList<?> list, Object value,
                                                          int index, boolean isSelected, boolean cellHasFocus) {
                super.getListCellRendererComponent(list, value, index, isSelected, cellHasFocus);
                if (value instanceof Mode m) setText(m.label());
                return this;
            }
        });
        modeCombo.setMaximumSize(new Dimension(Integer.MAX_VALUE, 28));
        modeCombo.setAlignmentX(Component.LEFT_ALIGNMENT);
        modeCombo.addActionListener(e -> {
            Mode m = (Mode) modeCombo.getSelectedItem();
            if (m != null) {
                sim.robot().setSelectedMode(m);
                refresh();
                sim.requestFocusInWindow();
            }
        });
        add(modeCombo);

        add(Box.createVerticalStrut(8));
        JLabel manualHint = new JLabel("<html><body style='width:220px'>"
                + "Manuel modda yön tuşları (↑ ↓ ← →) veya W/A/S/D ile hareket ettirebilirsiniz.</body></html>");
        manualHint.setForeground(new Color(0x888888));
        manualHint.setAlignmentX(Component.LEFT_ALIGNMENT);
        add(manualHint);

        add(Box.createVerticalStrut(12));
        add(separator());
        add(sectionLabel("Hız"));
        speedSlider = new JSlider(20, 400, sim.tickDelayMs());
        speedSlider.setInverted(true); // sol = yavaş, sağ = hızlı
        speedSlider.setMajorTickSpacing(100);
        speedSlider.setPaintTicks(true);
        speedSlider.setAlignmentX(Component.LEFT_ALIGNMENT);
        speedSlider.setMaximumSize(new Dimension(Integer.MAX_VALUE, 40));
        speedSlider.setOpaque(false);
        speedSlider.addChangeListener(e -> sim.setTickDelayMs(speedSlider.getValue()));
        add(speedSlider);

        add(Box.createVerticalStrut(12));
        add(separator());
        add(sectionLabel("Durum"));

        activeModeLabel = labelRow("Aktif mod:", "-");
        positionLabel = labelRow("Konum:", "-");
        ticksLabel = labelRow("Tick:", "0");

        add(Box.createVerticalStrut(8));
        add(new JLabel("Batarya"));
        batteryBar = new JProgressBar(0, 100);
        batteryBar.setStringPainted(true);
        batteryBar.setAlignmentX(Component.LEFT_ALIGNMENT);
        batteryBar.setMaximumSize(new Dimension(Integer.MAX_VALUE, 22));
        add(batteryBar);

        add(Box.createVerticalStrut(6));
        add(new JLabel("Temizlenen alan"));
        cleanBar = new JProgressBar(0, 100);
        cleanBar.setStringPainted(true);
        cleanBar.setAlignmentX(Component.LEFT_ALIGNMENT);
        cleanBar.setMaximumSize(new Dimension(Integer.MAX_VALUE, 22));
        cleanBar.setForeground(new Color(0x27AE60));
        add(cleanBar);

        add(Box.createVerticalStrut(16));
        add(separator());

        startPauseBtn = new JButton("Başlat");
        startPauseBtn.setAlignmentX(Component.LEFT_ALIGNMENT);
        startPauseBtn.setMaximumSize(new Dimension(Integer.MAX_VALUE, 32));
        startPauseBtn.addActionListener(e -> {
            sim.toggleRunning();
            refresh();
            sim.requestFocusInWindow();
        });
        add(Box.createVerticalStrut(8));
        add(startPauseBtn);

        resetBtn = new JButton("Sıfırla");
        resetBtn.setAlignmentX(Component.LEFT_ALIGNMENT);
        resetBtn.setMaximumSize(new Dimension(Integer.MAX_VALUE, 28));
        resetBtn.addActionListener(e -> {
            sim.resetAll();
            modeCombo.setSelectedItem(sim.robot().selectedMode());
            refresh();
            sim.requestFocusInWindow();
        });
        add(Box.createVerticalStrut(6));
        add(resetBtn);

        add(Box.createVerticalStrut(16));
        add(separator());
        add(sectionLabel("Açıklama"));
        JLabel legend = new JLabel("<html><body style='width:220px'>"
                + "<b style='color:#27AE60'>■</b> Şarj istasyonu &nbsp; "
                + "<b style='color:#6B8E23'>■</b> Koltuk<br/>"
                + "<b style='color:#8B5A2B'>■</b> Masa &nbsp; "
                + "<b style='color:#C44569'>■</b> Vazo<br/>"
                + "<b style='color:#444444'>■</b> Duvar<br/>"
                + "Bej hücreler kirli, beyaz hücreler temizlenmiştir. "
                + "Batarya %" + (int) Robot.LOW_BATTERY_THRESHOLD
                + "'in altına düşünce BFS ile en kısa yoldan istasyona döner."
                + "</body></html>");
        legend.setAlignmentX(Component.LEFT_ALIGNMENT);
        add(legend);

        sim.setOnTick(p -> refresh());
        refresh();
    }

    private JLabel sectionLabel(String text) {
        JLabel l = new JLabel(text);
        l.setFont(l.getFont().deriveFont(Font.BOLD, 13f));
        l.setAlignmentX(Component.LEFT_ALIGNMENT);
        l.setBorder(BorderFactory.createEmptyBorder(4, 0, 4, 0));
        return l;
    }

    private JSeparator separator() {
        JSeparator s = new JSeparator();
        s.setAlignmentX(Component.LEFT_ALIGNMENT);
        s.setMaximumSize(new Dimension(Integer.MAX_VALUE, 6));
        return s;
    }

    private JLabel labelRow(String key, String value) {
        JLabel l = new JLabel(key + " " + value);
        l.setAlignmentX(Component.LEFT_ALIGNMENT);
        add(l);
        return l;
    }

    public void refresh() {
        Robot r = sim.robot();
        startPauseBtn.setText(sim.isRunning() ? "Duraklat" : "Başlat");
        activeModeLabel.setText("Aktif mod: " + r.activeMode().label());
        positionLabel.setText("Konum: (" + r.x() + ", " + r.y() + ")");
        ticksLabel.setText("Tick: " + sim.ticks());
        int battery = (int) Math.round(r.battery());
        batteryBar.setValue(battery);
        batteryBar.setString(battery + " %");
        if (battery <= Robot.LOW_BATTERY_THRESHOLD) {
            batteryBar.setForeground(new Color(0xC0392B));
        } else if (battery <= 50) {
            batteryBar.setForeground(new Color(0xE67E22));
        } else {
            batteryBar.setForeground(new Color(0x27AE60));
        }
        int clean = (int) Math.round(sim.room().cleanRatio() * 100);
        cleanBar.setValue(clean);
        cleanBar.setString(clean + " %");
    }
}
