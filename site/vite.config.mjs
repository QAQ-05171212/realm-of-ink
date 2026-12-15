import { defineConfig } from 'vite';
import { resolve } from 'node:path';

export default defineConfig({
  base: './',
  build: {
    rolldownOptions: {
      input: {
        game: resolve(import.meta.dirname, 'index.html'),
        courtyard: resolve(import.meta.dirname, 'courtyard.html'),
        adventure: resolve(import.meta.dirname, 'adventure.html'),
        atelier: resolve(import.meta.dirname, 'atelier.html'),
        lab: resolve(import.meta.dirname, 'space-lab.html'),
        shadow: resolve(import.meta.dirname, 'shadow-lab.html'),
      },
    },
  },
});
