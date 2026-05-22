package com.ailens.robotvac.algorithm;

import com.ailens.robotvac.model.Room;

import java.util.ArrayDeque;
import java.util.ArrayList;
import java.util.Collections;
import java.util.Deque;
import java.util.List;

/**
 * Grid üzerinde en kısa yolu bulan BFS (Breadth First Search) algoritması.
 * Çıkış: başlangıç dahil hedefe kadar hücre listesi; yol yoksa boş liste.
 */
public final class PathFinder {

    private PathFinder() {}

    public static List<int[]> shortestPath(Room room, int sx, int sy, int tx, int ty) {
        if (!room.isWalkable(sx, sy) || !room.isWalkable(tx, ty)) {
            return Collections.emptyList();
        }
        int cols = room.cols();
        int rows = room.rows();
        int[][] prevX = new int[cols][rows];
        int[][] prevY = new int[cols][rows];
        boolean[][] visited = new boolean[cols][rows];
        for (int x = 0; x < cols; x++) {
            for (int y = 0; y < rows; y++) {
                prevX[x][y] = -1;
                prevY[x][y] = -1;
            }
        }

        Deque<int[]> queue = new ArrayDeque<>();
        queue.add(new int[]{sx, sy});
        visited[sx][sy] = true;
        boolean found = sx == tx && sy == ty;

        while (!queue.isEmpty() && !found) {
            int[] cur = queue.poll();
            for (int[] n : room.walkableNeighbors(cur[0], cur[1])) {
                if (!visited[n[0]][n[1]]) {
                    visited[n[0]][n[1]] = true;
                    prevX[n[0]][n[1]] = cur[0];
                    prevY[n[0]][n[1]] = cur[1];
                    if (n[0] == tx && n[1] == ty) {
                        found = true;
                        break;
                    }
                    queue.add(n);
                }
            }
        }

        if (!found) return Collections.emptyList();

        List<int[]> path = new ArrayList<>();
        int cx = tx;
        int cy = ty;
        while (!(cx == sx && cy == sy)) {
            path.add(new int[]{cx, cy});
            int px = prevX[cx][cy];
            int py = prevY[cx][cy];
            cx = px;
            cy = py;
        }
        path.add(new int[]{sx, sy});
        Collections.reverse(path);
        return path;
    }
}
