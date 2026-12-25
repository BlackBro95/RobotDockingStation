<div align="center">

<img src="../workshop/media/Flydo_Docking_Station_Thumbnail_v2%281%29.webp" width="680" alt="Flydo Docking Station">

# Flydo Docking Station (FDS)

**Estacione. Recarregue. Realize manutenções. Aprimore. Resgate.**

[![Steam Workshop](https://img.shields.io/badge/Steam-Workshop-171a21?style=for-the-badge&logo=steam)](https://steamcommunity.com/sharedfiles/filedetails/?id=3860185723) [![Release](https://img.shields.io/github/v/release/BlackBro95/FlydoDockingStation?style=for-the-badge)](https://github.com/BlackBro95/FlydoDockingStation/releases/latest)

![DLC](https://img.shields.io/badge/DLC-Bionic_Booster_Pack-blue) [![License](https://img.shields.io/badge/License-View-lightgrey)](../LICENSE.txt)

[English](../README.md) · **Português Brasileiro** · [Русский](README.ru.md) · [한국어](README.ko.md) · [简体中文](README.zh-CN.md)

[Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3860185723) · [Releases](https://github.com/BlackBro95/FlydoDockingStation/releases) · [Changelog](../CHANGELOG.md)

</div>

---

Dê aos seus Corvoados um lugar para chamar de lar. O FDS amplia a automação em Oxygen Not Included com uma doca dedicada, logística de baterias, serviços técnicos e especialização dos robôs. Anteriormente Robot Docking Station (RDS).

## Novidades da 1.0.3

Novo nome, arte promocional e localização atualizada. O botão de gerenciamento segue o comportamento nativo: fica desabilitado até existir uma doca concluída ou um Corvoado vivo em qualquer asteroide. A disponibilidade é atualizada por eventos, sem temporizador adicional de consulta. Identificadores internos preservados.

## Docagem ECO

<div align="center">
<img src="../workshop/media/01%20charge%20and%20repair.gif" width="800" alt="Docagem ECO">
</div>

Corvoados ociosos retornam a uma doca com vaga livre. Estacionados, suspendem o consumo da bateria; docas energizadas recarregam baterias compatíveis até um limite configurável. Durante apagões a recarga pausa, mas o estacionamento ECO permanece disponível. Estacionamento e manutenção são independentes. Várias docas podem atender à frota.

## Logística de baterias

Três modelos adicionais de baterias recarregáveis incluem alternativas vedadas e de alta densidade. Mantenha reservas físicas de baterias carregadas, configure metas de abastecimento e priorize recarregáveis. A potência de recarga é compartilhada conforme a demanda; baterias descartáveis não são recarregadas.

## Manutenção técnica

<div align="center">
<img src="../workshop/media/02%20how%20it%20works.gif" width="800" alt="Manutenção técnica">
</div>

Duplicantes qualificados reparam robôs, instalam ou removem cartuchos, redefinem habilidades e desmontam robôs em uma baia energizada adequada, com os recursos necessários. A desmontagem é permanente; a recuperação de materiais depende da integridade. A estação 6 × 4 possui consoles animados, braço hidráulico e efeitos ECO e de serviço.

## Progressão e cartuchos

<div align="center">
<img src="../workshop/media/03%20back%20in%20the%20air.gif" width="800" alt="Progressão e cartuchos">
</div>

23 níveis e 23 habilidades em quatro grupos: industrial (carga, velocidade de trabalho e vagas de cartucho); energia e mobilidade (eficiência e velocidade de voo); operações aquáticas (proteção, movimento e trabalho submerso com os aprimoramentos necessários); suporte e emergência (transporte hospitalar e evacuação por sufocamento). Combine habilidades e cartuchos instaláveis para especializar cada robô.

## Gerenciamento da frota

<div align="center">
<img src="../workshop/media/04%20whole%20fleet.gif" width="800" alt="Gerenciamento da frota">
</div>

Consulte perfis, bateria, integridade, experiência, habilidades e cartuchos. Renomeie e localize robôs com acompanhamento nativo da câmera. Filtre, ordene por cartucho, selecione vários robôs e envie comandos coletivos entre asteroides: hibernar, despertar, solicitar reparos ou desmontagem e cancelar solicitações aplicáveis. O menu pausa o jogo e restaura o estado anterior ao fechar.

## Resgate de emergência

A assistência automática pode recuperar Corvoados sem energia quando os recursos e as condições de resgate permitem. Aprimoramentos especializados habilitam suporte adicional de emergência.

## Sua colônia, suas regras

Configure vagas, consumo de energia, eficiência e limites de recarga, reservas de baterias e assistência automática. Algumas configurações globais podem exigir reinicialização.

## Desempenho

As melhorias da 1.0.1 incluem gerenciamento de frota, habilidades e cartuchos mais responsivo, limpeza de memória entre carregamentos, redução de logs rotineiros e diagnósticos opcionais de desempenho, memória e integridade de saves.

## Instalação e compatibilidade

Requer Oxygen Not Included e The Bionic Booster Pack; build mínima 766861. Inscreva-se na Steam e habilite o mod no jogo, ou extraia a release compilada na pasta de mods locais. Não exige outros mods de Corvoados. Identificadores internos RDS permanecem inalterados; compatibilidade com mods sobrepostos não é garantida. Faça backup dos saves e evite cópias duplicadas ativas.

## Idiomas e contribuições

Cinco idiomas incluídos, com seleção automática/manual e traduções externas. Relate problemas com build do jogo, versão do mod, mods ativos, passos de reprodução e trechos relevantes do Player.log.

[Translation guide](../TRANSLATING.md) · [Issues](https://github.com/BlackBro95/FlydoDockingStation/issues) · [Contributing](../CONTRIBUTING.md)

## Compilação

A compilação no Linux requer SDK .NET, assemblies do jogo e Python para empacotamento.

```bash
git clone https://github.com/BlackBro95/FlydoDockingStation.git
cd FlydoDockingStation
chmod +x build.sh
./build.sh "$HOME/.config/unity3d/Klei/Oxygen Not Included/mods"
python3 tools/package_dist.py
```

## Créditos e licenciamento

DOUGLASDFS — criador e desenvolvedor. Peter Han — PLib 4.26.0 (MIT). Oxygen Not Included pertence à Klei Entertainment. Uso pessoal e modificações privadas são permitidos conforme a licença; redistribuição de material protegido exige autorização. Traduções comunitárias têm termos próprios.

[LICENSE](../LICENSE.txt) · [TRANSLATION LICENSE](../TRANSLATION_LICENSE.txt) · [THIRD-PARTY NOTICES](../THIRD_PARTY_NOTICES.txt)
