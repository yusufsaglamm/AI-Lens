package com.ailens.robotvac.ui;

import javax.swing.JFrame;
import javax.swing.JPanel;
import javax.swing.WindowConstants;
import java.awt.BorderLayout;

/** Uygulama ana penceresi. Simülasyon ve kontrol panellerini bir arada gösterir. */
public final class MainFrame extends JFrame {

    public MainFrame() {
        super("Robot Süpürge Simülasyonu");
        setDefaultCloseOperation(WindowConstants.EXIT_ON_CLOSE);

        SimulationPanel sim = new SimulationPanel();
        ControlPanel controls = new ControlPanel(sim);

        JPanel content = new JPanel(new BorderLayout());
        content.add(sim, BorderLayout.CENTER);
        content.add(controls, BorderLayout.EAST);
        setContentPane(content);

        pack();
        setLocationRelativeTo(null);
        setResizable(false);
    }
}
