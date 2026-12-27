# Landmark destinations

`src/Places/Sights.tsv` contains 1,163 destinations for navigation. It covers 1,086 sites grouped by metropolitan area in 16 cities and 77 additional ReCity sites. Some landmarks such as Versailles, Badaling and airports lie outside the city proper. The records do not add meshes, change terrain or indicate that a site is safe to land on.

## Data and provenance

- [Wikidata](https://www.wikidata.org/wiki/Wikidata:Licensing) supplies names and [P625](https://www.wikidata.org/wiki/Property:P625) coordinates under CC0. Each Q identifier can be checked by appending it to `https://www.wikidata.org/wiki/`.
- `selection.txt` orders the manually chosen Wikidata items by city. The initial pool came from [Wikidata Query Service](https://query.wikidata.org/) proximity searches ordered by sitelink count. The final selection adds individually chosen destinations. Each row contains the city and a list of item IDs separated by a vertical bar.
- `models.txt` links 76 of these sites to [ReCity](../../../Checks/landmarks.csv) model IDs. `other.txt` adds 77 more sites, each with a country code, Wikidata ID and English search alias. ReCity model coordinates take precedence to align with the installed landmark. These are the 153 standard landmarks, excluding the historical twin towers.
- [The Pentagon (Q11208)](https://www.wikidata.org/wiki/Q11208) supplies multilingual labels for model `Pentagon`. For a ReCity 1.1.1 manifest that predates this model, `catalog.py` uses the ReCity model center at 38.871000, −77.055962. [Empire State Building (Q9188)](https://www.wikidata.org/wiki/Q9188) is linked to model `ESB` under New York. Both destinations work offline.
- `chinese.txt` and `ALIASES` in `catalog.py` supplement missing translations and common search terms. The generator uses [OpenCC](https://github.com/yichen0831/opencc-python) for simplified and traditional Chinese. Every record has English and both Chinese forms. Other language coverage varies by site. Identical aliases are stored once.
- Fields are tab-separated latitude, longitude, two-letter country or region code, English name, then `language=name` aliases. `=value` adds a search synonym and `@=city` identifies the associated city. Latitude and longitude are decimal degrees. A coordinate may reference a center, entrance or point in a larger complex.

## Rebuild

Use Python 3.10 or newer in a development environment. Run these commands from this folder in the ReCity source tree.

```sh
python -m pip install requests opencc-python-reimplemented==0.1.7
python catalog.py build ../../../Checks/landmarks.csv
```

Only developers rebuilding the catalog need network access or Python. The generator caches responses in the ignored `cache` folder. Fresh Wikidata responses can change name variants or coordinates. The checked-in TSV is the release input. The optional `python catalog.py discover` command refreshes candidate lists for manual review without changing the selection. The build checks minimum and maximum counts, unique coordinates, city proximity, names and coverage of the ReCity manifest.
