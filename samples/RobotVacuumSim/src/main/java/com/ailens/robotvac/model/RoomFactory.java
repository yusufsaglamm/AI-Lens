package com.ailens.robotvac.model;

/**
 * Örnek oda düzenleri. Duvarlar, koltuklar, vazo ve masa gibi engelleri
 * yerleştirir ve şarj istasyonunu konumlandırır.
 */
public final class RoomFactory {

    private RoomFactory() {}

    public static Room livingRoom(int cols, int rows) {
        Room room = new Room(cols, rows);

        // Çevredeki duvarlar
        for (int x = 0; x < cols; x++) {
            room.setKind(x, 0, CellKind.WALL);
            room.setKind(x, rows - 1, CellKind.WALL);
        }
        for (int y = 0; y < rows; y++) {
            room.setKind(0, y, CellKind.WALL);
            room.setKind(cols - 1, y, CellKind.WALL);
        }

        // Üst tarafta uzun koltuk
        room.fillRect(4, 2, 7, 2, CellKind.SOFA);

        // Sağ üstte küçük masa
        room.fillRect(cols - 7, 3, 3, 2, CellKind.TABLE);

        // Merkezde sehpa
        room.fillRect(cols / 2 - 2, rows / 2 - 1, 4, 2, CellKind.TABLE);

        // Sol altta L şeklinde koltuk
        room.fillRect(2, rows - 6, 2, 4, CellKind.SOFA);
        room.fillRect(2, rows - 4, 5, 2, CellKind.SOFA);

        // Sağ tarafta dikey koltuk
        room.fillRect(cols - 4, rows / 2 + 1, 2, 4, CellKind.SOFA);

        // Vazolar (tekil hücre)
        room.setKind(cols - 3, 2, CellKind.VASE);
        room.setKind(cols / 2 + 5, rows - 3, CellKind.VASE);
        room.setKind(3, rows / 2 - 2, CellKind.VASE);

        // Şarj istasyonunu sol üst köşede, duvarın hemen içine yerleştir
        room.setKind(1, 1, CellKind.CHARGER);

        return room;
    }
}
