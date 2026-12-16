# Aura Desk · Site de lançamento

Na pasta `site`, use Node 22.12+ e rode `npm install` e `npm run dev`. Para testar a distribuição, rode `npm run build` e `npm run preview`. A saída estática fica em `dist`. Na Vercel, escolha Vite e raiz `site`. Não exige banco nem variáveis de ambiente.

- Edite textos, metadados e links de versão em `index.html`. Gere novamente o QR ao alterar o link do APK.
- Ajuste cores e tamanhos em `style.css`, transições em `main.js` e ângulos em `phone.js`.
- Troque as capturas WebP em `public`. O modelo próprio já está comprimido. Para recriar, use `node make.mjs` e `npx @gltf-transform/cli meshopt phone.glb public/phone.glb`.
- O APK e o ZIP são distribuídos pelo GitHub. A página não simula disponibilidade nas lojas.

Referências de direção visual usadas no planejamento

- [WallUp](https://dribbble.com/shots/7043380-Wallpaper-App-WallUp) para dar protagonismo ao wallpaper.
- [Wallpaper App UI](https://dribbble.com/shots/26293405-Wallpaper-App-UI) para a leitura das prévias.
- [Interactive 3D Tech Product](https://www.behance.net/gallery/232890727/Corporate-Website-with-3D-Product-UIUX-Webflow) para a apresentação do produto com rolagem.
