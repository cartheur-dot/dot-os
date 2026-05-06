## Musings on a dot circuit

Here is a primarily philosophical area to muse about the circuit under contemplation.

### Cast of characters

* LM555
* 74LS00
* 74LS04
* 74LS40
* 74LS75
* 74LS85
* 74LS93
* 74LS151
* 74LS153
* 74LS240

_What can be stated in detail?_

### 555 timer

This is set in astable mode, i.e., as an oscillator. The general connectivity diagram is:

![diagram](/kicad/images/astable-555.jpg)

When we want to compute the output frequency (period):

![period](/kicad/images/period.jpg)

Therefore, according to figure 4.1 in Heiserman (1987):

![fig.4.1](/images/Rodney-II/fig4.1.png)

Using the values in table 4.1:

![tab.4.1](/images/Rodney-II/tab4.1.png)

The equation for _frequency_:

$f = 1/T = 1.44 / (R1 + 2*R2)*C1$ 

In terms of _dot_, these values are:

* R1 = 15k $$\Omega$$
* R2 = 1.8k $$\Omega$$
* C1 = 0.1 $$\mu$$ F
* $f = 1.44 / (15000 + 3600) * 0.000001 = 0.0186 Hz$

Or - 0.0186Hz, fed to pin 14 of `Z201`. $Is-this-really-true?$

The equation for _duty cycle_:

$D = (R1 + R2 / R1 + 2*R2) * 100$ 

`C1` charges through `R1` and `R2` but discharges through `R2` alone so duty cycle will be greater than 50%. However, to obtain a duty cycle very close to 50%, choose a resistor combination for the desired frequency such that `R1` is much smaller than `R2`, as for _dot_:

$D = (15000 + 1800 / 15000 + 3600) * 100 = 90.32$%