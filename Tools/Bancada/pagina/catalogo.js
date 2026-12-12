// Bancada de Animação: o CATÁLOGO DE PEÇAS (F2-E3), lido do arquivo perfis/catalogo_pecas.json. Uma fonte só: o mesmo
// arquivo é lido pelo servidor (composicoes.py), por este módulo (página e Node) e pelo roteiro do Godot.
// No Node lê do disco; no navegador pede ao servidor da bancada pela rota de sempre dos perfis (servir.py /perfil/<nome>).

const ONDE = new URL('../perfis/catalogo_pecas.json', import.meta.url);
const noNode = typeof process !== 'undefined' && !!process.versions?.node;
const texto = noNode ? (await import('node:fs')).readFileSync(ONDE, 'utf8') : await (await fetch('/perfil/catalogo_pecas', { cache: 'no-store' })).text();

export const FORMATO_CATALOGO = 'bancada-catalogo-pecas';
/** O catálogo como está no arquivo: { formato, versao, materiais, pecas: [{ nome, vfx, parametros, eixos, material_padrao, materiais }] }. */
export const CATALOGO = JSON.parse(texto);
if (CATALOGO.formato !== FORMATO_CATALOGO || CATALOGO.versao !== 1 || !Array.isArray(CATALOGO.pecas)) throw new Error('perfis/catalogo_pecas.json: formato inesperado');
