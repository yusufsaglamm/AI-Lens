package com.ailens.robotvac;

import com.ailens.robotvac.ui.MainFrame;

import javax.swing.SwingUtilities;
import javax.swing.UIManager;

/** Uygulamanın giriş noktası. */
public final class Main {

    private Main() {}

    public static void main(String[] args) {
        try {
            UIManager.setLookAndFeel(UIManager.getSystemLookAndFeelClassName());
        } catch (Exception ignored) {
            // Sistem L&F yüklenemese de varsayılanla devam ederiz.
        }
        SwingUtilities.invokeLater(() -> new MainFrame().setVisible(true));
    }
}
