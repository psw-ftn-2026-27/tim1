// Example tours of the home page. They are drawings, not offers: guests may not read the published
// tours yet, and a real tour has neither a place nor a cover photograph to show here.
export interface SampleTour {
  place: string;
  name: string;
  byBike: boolean;
  distanceKm: number;
  time: number;
  timeUnit: string;
  image: string;
  // How dark the layer over the image is at its top, middle and bottom, so that white text has a
  // contrast of 4.5:1. Measured from the brightest parts of each image.
  shade: [top: number, middle: number, bottom: number];
  path: string;
  stops: SampleStop[];
}

export interface SampleStop {
  name: string;
  // Position on the path, in percent of the drawing.
  x: number;
  y: number;
  labelAbove?: boolean;
}

export const SAMPLE_TOURS: SampleTour[] = [
  {
    place: 'Uvac',
    name: 'Iznad meandara',
    byBike: false,
    distanceKm: 9,
    time: 3,
    timeUnit: 'h',
    image: 'reel-uvac.jpg',
    shade: [0.52, 0.2, 0.2],
    path: 'M20 120C90 120 90 30 160 30S230 140 300 140S370 30 440 30S510 130 580 110',
    stops: [
      { name: 'Veliki vrh', x: 21.7, y: 21.6 },
      { name: 'Ledena pećina', x: 52.2, y: 81.5 },
      { name: 'Molitva', x: 93, y: 66.1 },
    ],
  },
  {
    place: 'Đerdap',
    name: 'Uz Dunav do Kladova',
    byBike: true,
    distanceKm: 96,
    time: 2,
    timeUnit: 'dana',
    image: 'reel-djerdap.jpg',
    shade: [0.52, 0.2, 0.2],
    path: 'M20 40C110 40 150 60 200 100S300 160 350 120S390 30 450 30S540 70 580 130',
    stops: [
      { name: 'Golubac', x: 6.9, y: 23.8 },
      { name: 'Lepenski Vir', x: 37.1, y: 68.5 },
      { name: 'Donji Milanovac', x: 70.2, y: 20.9 },
      { name: 'Kladovo', x: 96.7, y: 76.5 },
    ],
  },
  {
    place: 'Stara planina',
    name: 'Od vrha do vrha',
    byBike: false,
    distanceKm: 17,
    time: 7,
    timeUnit: 'h',
    image: 'reel-stara-planina.jpg',
    shade: [0.62, 0.34, 0.2],
    path: 'M20 145C70 145 90 80 130 80S180 110 220 100S280 30 330 40S390 90 430 75S520 20 580 25',
    stops: [
      { name: 'Babin zub', x: 9.1, y: 78.6 },
      { name: 'Žarkova čuka', x: 50.2, y: 24.8 },
      { name: 'Midžor', x: 94.7, y: 14.5 },
    ],
  },
  {
    place: 'Fruška gora',
    name: 'Od manastira do manastira',
    byBike: true,
    distanceKm: 42,
    time: 4,
    timeUnit: 'h',
    image: 'reel-fruska-gora.jpg',
    shade: [0.56, 0.28, 0.26],
    path: 'M20 100C80 40 130 50 180 80S270 150 330 110S410 30 470 45S550 100 580 70',
    stops: [
      { name: 'Krušedol', x: 7.2, y: 46.8, labelAbove: true },
      { name: 'Grgeteg', x: 34.1, y: 56.1 },
      { name: 'Novo Hopovo', x: 64.3, y: 39.5, labelAbove: true },
      { name: 'Vrdnik', x: 96.7, y: 41.2 },
    ],
  },
  {
    place: 'Tara',
    name: 'Šumom do vidikovca',
    byBike: false,
    distanceKm: 11,
    time: 4,
    timeUnit: 'h',
    image: 'reel-tara.jpg',
    shade: [0.58, 0.3, 0.2],
    path: 'M20 140C90 150 100 100 160 105S230 130 280 90S370 90 410 60S510 40 580 30',
    stops: [
      { name: 'Mitrovac', x: 8.4, y: 82.7 },
      { name: 'Banjska stena', x: 93.8, y: 18.9 },
    ],
  },
];

export const REEL_PLACES = [
  'Palić',
  'Tara',
  'Gamzigrad',
  'Kopaonik',
  'Fruška gora',
  'Resava',
  'Zlatibor',
  'Đerdap',
  'Studenica',
  'Vlasina',
  'Uvac',
  'Vršac',
  'Sokobanja',
  'Stara planina',
  'Golija',
  'Đavolja varoš',
];
