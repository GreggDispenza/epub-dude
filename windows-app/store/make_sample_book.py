"""Builds 'The Lantern Keeper of Merrow Point', an original short story used as the sample book
for EPUB Dude's screenshots and demos. (Text written for this project; free to use with the app.)

Usage: python make_sample_book.py <output.epub>
"""
import sys, zipfile, html

TITLE = "The Lantern Keeper of Merrow Point"
AUTHOR = "EPUB Dude Sample Library"

CHAPTERS = [
("The Last Ferry", [
"The ferry to Merrow Point ran twice a week in winter, and Ines Calloway arrived on the second one with a suitcase, a borrowed coat, and a letter that said only: <em>The lamp must be kept. Ask for Tobias.</em> The deckhand read the envelope, looked at her for a long moment, and pointed past the harbour to where a white tower stood against the grey, as plain and certain as a finger raised in warning.",
"The village was nine houses, a chapel with no bell, and a shop that sold paraffin, oranges, and postcards of the lighthouse taken in better weather. Smoke leaned sideways from every chimney. A woman sweeping her step stopped when Ines passed, not unkindly, the way people stop for a funeral they were not invited to.",
"Tobias turned out to be very old and very tall, folded into a chair beside the stove in the keeper's cottage as if someone had put him away for the season. He did not ask about the letter. He asked whether she was afraid of heights, of the dark, or of being alone, and when she said <em>a little, of all three</em>, he nodded as though she had given the only correct answer.",
"“Good,” he said. “The ones who are afraid of nothing never last the winter. They stop paying attention.”",
"That night he took her up the tower. One hundred and twelve steps, iron, spiralling, each one worn into a shallow dish by a century of boots. At the top the lamp room was warm and loud with the sound of the mechanism turning, and through the great glass lens the beam swept out across the water, catching the white crests of the waves one by one, as if counting them.",
]),
("Rules for Keeping a Light", [
"The rules were written on a card nailed beside the logbook, in a hand that changed every few lines as different keepers had added to them over the years.",
"<em>Wind the clockwork every four hours. Trim the wick at dusk and at midnight. Polish the lens before sunrise, with the soft cloth, never the rough one. Record every ship you see.</em> And then, lower down, in pencil so faint she had to tilt the card to the lamp: <em>If the light goes out, do not go down. Wait.</em><sup><a href=\"ch4.xhtml#note1\" epub:type=\"noteref\">1</a></sup>",
"She asked Tobias what the last rule meant. He was cleaning his spectacles on the corner of his shirt and took a long time to answer.",
"“It means what it says. Most nights nothing happens. Some nights the wind finds a way in, or the oil runs thin, and the lamp gutters. You will want to run downstairs for help. Don’t. Whatever needs doing, it needs doing up here.”",
"For the first week she followed the rules exactly, the way one follows a recipe in a stranger’s kitchen. She learned the sound the clockwork made when it was about to slow. She learned which step creaked and which one rang. She learned to read the sea from the top of the tower: the flat grey of an easy night, the dark scalloped pattern that meant a storm was walking in from the west.",
"She recorded every ship. There were not many. A trawler named <em>Constance</em>. A grain boat with a yellow funnel. Once, very late, a sailing yacht with no lights at all, slipping past the headland like a thought she had almost had.",
]),
("The Night the Light Went Out", [
"It happened in the third week, on a night when the wind had been rising since noon. Tobias had gone to bed early with a cough, and Ines was alone in the lamp room, writing up the log, when the flame shrank to a blue bead and went out.",
"The dark was immediate and total. Then, slowly, it was not total: there was the faint grey square of the window, and below it the paler line of the surf, and far out, so far it might have been imagined, a single green light rising and falling with the swell.",
"Her whole body wanted to go down the stairs. To wake Tobias, to find a match, to be anywhere but alone at the top of a dark tower with a ship out there trusting a light that was no longer burning. She put her hand on the rail. She thought of the pencilled line on the card.",
"<em>Wait.</em>",
"So she waited, and in the waiting her eyes adjusted, and she saw what she would not have seen with the lamp lit: a hairline crack in the glass of the gallery door, and a thin cold thread of wind coming through it, straight onto the wick. She stuffed the crack with the soft cloth — the one for the lens, which she would apologise for later — and struck a match from the tin in her pocket, and the flame climbed back up, yellow and steady.",
"The beam swung out across the water. The green light was closer now, and as she watched it turned, slowly, away from the rocks and towards the open sea.",
]),
("Morning", [
"Tobias found her at dawn, polishing the lens with the rough cloth because the soft one was jammed into the door. He looked at the cloth, and the crack, and the logbook, where she had written the time the light went out and the time it came back: <em>eleven minutes</em>.",
"“Eleven minutes,” he said. “What did you see?”",
"She told him about the green light and the ship that turned away. He listened without interrupting, and when she finished he took the pencil from behind his ear and, beneath the last rule on the card, wrote a new line in his careful, shaking hand.",
"<em>Some things you can only see in the dark.</em>",
"The ferry came again on Thursday. Ines watched it arrive from the top of the tower, and watched it leave, and did not go down to meet it.",
]),
]

NOTE = "<p id=\"note1\"><b>1.</b> Keepers’ logbooks at Merrow Point record eleven nights on which the light failed between 1891 and 1968. No ship was lost on any of them.</p>"

COVER_SVG = """<svg xmlns="http://www.w3.org/2000/svg" width="1200" height="1800" viewBox="0 0 1200 1800">
<defs>
 <linearGradient id="sky" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#0b1d33"/><stop offset=".55" stop-color="#1f3f62"/><stop offset="1" stop-color="#2f5d7e"/></linearGradient>
 <radialGradient id="glow" cx=".5" cy=".5" r=".5"><stop offset="0" stop-color="#ffe7a3" stop-opacity=".95"/><stop offset="1" stop-color="#ffe7a3" stop-opacity="0"/></radialGradient>
 <linearGradient id="beam" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#ffe7a3" stop-opacity=".55"/><stop offset="1" stop-color="#ffe7a3" stop-opacity="0"/></linearGradient>
</defs>
<rect width="1200" height="1800" fill="url(#sky)"/>
<g fill="#fff" opacity=".7"><circle cx="140" cy="160" r="3"/><circle cx="380" cy="90" r="2"/><circle cx="1010" cy="140" r="3"/><circle cx="860" cy="260" r="2"/><circle cx="260" cy="330" r="2"/><circle cx="1100" cy="400" r="2"/><circle cx="620" cy="70" r="2"/></g>
<polygon points="640,700 1200,520 1200,880" fill="url(#beam)"/>
<circle cx="640" cy="700" r="170" fill="url(#glow)"/>
<path d="M600 700 L680 700 L705 1180 L575 1180 Z" fill="#e9eef2"/>
<path d="M590 840 h100 v40 h-100z M585 980 h112 v40 h-112z" fill="#b8322a"/>
<rect x="595" y="660" width="90" height="50" fill="#ffe7a3"/><path d="M585 660 L640 610 L695 660 Z" fill="#14283f"/>
<path d="M0 1180 C200 1150 380 1200 560 1170 C760 1140 980 1200 1200 1160 L1200 1800 L0 1800 Z" fill="#0d2238"/>
<path d="M0 1240 C220 1210 420 1260 640 1230 C860 1200 1020 1250 1200 1225" stroke="#4f7da0" stroke-width="5" fill="none" opacity=".6"/>
<text x="600" y="1430" font-family="Georgia, serif" font-size="92" fill="#ffffff" text-anchor="middle">The Lantern Keeper</text>
<text x="600" y="1530" font-family="Georgia, serif" font-size="64" fill="#ffe7a3" text-anchor="middle" font-style="italic">of Merrow Point</text>
<text x="600" y="1690" font-family="Georgia, serif" font-size="34" fill="#9fb8cc" text-anchor="middle" letter-spacing="6">A SHORT STORY</text>
</svg>"""

MAP_SVG = """<svg xmlns="http://www.w3.org/2000/svg" width="800" height="420" viewBox="0 0 800 420">
<rect width="800" height="420" fill="#f3ecdc"/>
<path d="M0 260 C120 230 200 300 320 270 C430 240 470 160 560 170 C650 180 700 250 800 230 L800 420 L0 420Z" fill="#c9d9e3"/>
<path d="M560 170 C600 150 640 120 660 90 C690 60 730 70 760 60" stroke="#8a7a5c" stroke-width="3" fill="none"/>
<circle cx="560" cy="170" r="9" fill="#b8322a"/><text x="575" y="160" font-family="Georgia" font-size="22" fill="#3b3326">Merrow Point light</text>
<g fill="#6f6250"><rect x="420" y="210" width="12" height="10"/><rect x="440" y="214" width="12" height="10"/><rect x="460" y="208" width="12" height="10"/></g>
<text x="380" y="250" font-family="Georgia" font-size="20" fill="#3b3326">village</text>
<path d="M90 330 q40 -12 80 0 t80 0" stroke="#7d9db3" stroke-width="2" fill="none"/>
<text x="60" y="380" font-family="Georgia" font-size="20" font-style="italic" fill="#56708a">to the mainland — ferry Mon &amp; Thu</text>
</svg>"""

CSS = """body { font-family: Georgia, serif; }
h1 { text-align: center; font-weight: normal; font-size: 1.7em; margin: 2em 0 .3em; }
.num { text-align: center; text-transform: uppercase; letter-spacing: .25em; font-size: .75em; color: #8a7a5c; margin-top: 3em; }
p { text-indent: 1.3em; margin: 0; }
h1 + p, .first { text-indent: 0; }
h1 + p::first-letter { font-size: 3.1em; float: left; line-height: .9; padding: .05em .08em 0 0; color: #b8322a; }
figure { margin: 1.2em 0; text-align: center; }
figcaption { font-size: .85em; font-style: italic; color: #6f6250; }
.notes { margin-top: 2em; border-top: 1px solid #ccc; padding-top: .8em; font-size: .9em; }
.notes p { text-indent: 0; }"""

def xhtml(title, body):
    return f"""<?xml version="1.0" encoding="utf-8"?>
<!DOCTYPE html>
<html xmlns="http://www.w3.org/1999/xhtml" xmlns:epub="http://www.idpf.org/2007/ops" lang="en">
<head><title>{html.escape(title)}</title><link rel="stylesheet" type="text/css" href="../css/book.css"/></head>
<body>{body}</body></html>"""

def main(out):
    words = ["One", "Two", "Three", "Four"]
    with zipfile.ZipFile(out, "w") as z:
        z.writestr(zipfile.ZipInfo("mimetype"), "application/epub+zip", compress_type=zipfile.ZIP_STORED)
        D = zipfile.ZIP_DEFLATED
        z.writestr("META-INF/container.xml", '<?xml version="1.0"?><container version="1.0" xmlns="urn:oasis:names:tc:opendocument:xmlns:container"><rootfiles><rootfile full-path="OEBPS/content.opf" media-type="application/oebps-package+xml"/></rootfiles></container>', compress_type=D)
        z.writestr("OEBPS/css/book.css", CSS, compress_type=D)
        z.writestr("OEBPS/images/cover.svg", COVER_SVG, compress_type=D)
        z.writestr("OEBPS/images/map.svg", MAP_SVG, compress_type=D)
        z.writestr("OEBPS/text/cover.xhtml", xhtml("Cover", '<div style="text-align:center"><img src="../images/cover.svg" alt="Cover" style="height:100%"/></div>'), compress_type=D)
        for i, (name, paras) in enumerate(CHAPTERS, 1):
            body = f'<p class="num">Chapter {words[i-1]}</p><h1 id="c{i}">{name}</h1>\n' + "\n".join(f"<p>{p}</p>" for p in paras)
            if i == 1:
                body = body.replace("</p>\n<p>The village", '</p>\n<figure><img src="../images/map.svg" alt="Map of Merrow Point"/><figcaption>Merrow Point and the village, from the keeper’s log.</figcaption></figure>\n<p>The village', 1)
            if i == 4:
                body += f'<aside epub:type="footnote" class="notes">{NOTE}</aside>'
            z.writestr(f"OEBPS/text/ch{i}.xhtml", xhtml(name, body), compress_type=D)
        nav = "".join(f'<li><a href="text/ch{i}.xhtml">{words[i-1]}. {html.escape(n)}</a></li>' for i, (n, _) in enumerate(CHAPTERS, 1))
        z.writestr("OEBPS/nav.xhtml", f'<?xml version="1.0" encoding="utf-8"?><html xmlns="http://www.w3.org/1999/xhtml" xmlns:epub="http://www.idpf.org/2007/ops"><head><title>Contents</title></head><body><nav epub:type="toc"><ol><li><a href="text/cover.xhtml">Cover</a></li>{nav}<li><a href="text/ch4.xhtml#note1">Notes</a></li></ol></nav></body></html>', compress_type=D)
        items = "".join(f'<item id="ch{i}" href="text/ch{i}.xhtml" media-type="application/xhtml+xml"/>' for i in range(1, len(CHAPTERS) + 1))
        spine = "".join(f'<itemref idref="ch{i}"/>' for i in range(1, len(CHAPTERS) + 1))
        z.writestr("OEBPS/content.opf", f"""<?xml version="1.0" encoding="utf-8"?>
<package xmlns="http://www.idpf.org/2007/opf" version="3.0" unique-identifier="uid">
<metadata xmlns:dc="http://purl.org/dc/elements/1.1/">
<dc:identifier id="uid">urn:uuid:epubdude-sample-lantern-keeper</dc:identifier>
<dc:title>{TITLE}</dc:title><dc:creator>{AUTHOR}</dc:creator><dc:language>en</dc:language>
<dc:publisher>EPUB Dude</dc:publisher><dc:date>2026</dc:date>
<dc:description>A short story about a lighthouse, a winter, and eleven minutes of darkness. Included as a sample book with EPUB Dude.</dc:description>
<meta property="dcterms:modified">2026-12-03T00:00:00Z</meta>
</metadata>
<manifest>
<item id="nav" href="nav.xhtml" media-type="application/xhtml+xml" properties="nav"/>
<item id="css" href="css/book.css" media-type="text/css"/>
<item id="coverimg" href="images/cover.svg" media-type="image/svg+xml" properties="cover-image"/>
<item id="map" href="images/map.svg" media-type="image/svg+xml"/>
<item id="cover" href="text/cover.xhtml" media-type="application/xhtml+xml"/>
{items}</manifest>
<spine><itemref idref="cover"/>{spine}</spine>
</package>""", compress_type=D)
    print("wrote", out)

if __name__ == "__main__":
    main(sys.argv[1])
