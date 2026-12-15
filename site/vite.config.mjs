import { defineConfig } from 'vite';
import { resolve } from 'node:path';

export default defineConfig({
  base: './',
  build: {
    rolldownOptions: {
      input: {
        game: resolve(import.meta.dirname, 'index.html'),
        adventure: resolve(import.meta.dirname, 'adventure.html'),
        lab: resolve(import.meta.dirname, 'space-lab.html'),
        shadow: resolve(import.meta.dirname, 'shadow-lab.html'),
      },
    },
  },
});
