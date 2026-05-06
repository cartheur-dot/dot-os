## The structured TTL vision

_Statement of Purpose_

Subsequent to the lead-in from Heiserman [1987](/doc/Heiserman--1987.pdf), the circuits of [fig4.1](/images/fig4.1.png) and [fig5.1](/images/fig5.1.png) that creates an input interface, for a processing unit 6309, will work _Ideal_ based on storage and magnitude comparison of what comes via the input interface.

![fig.1](/TTL/images/fig.1.png)

As the datasheet specifies and with reference to the [quinary](/model/README.md), `A` is a 4-bit number where `A3` is the MSB and `A0` is the LSB. Starting from the left of the timing diagram, ignore the section where all `A` signals are red. In the 1st square where all `A` signals are black, the 4-bit binary value is `1001`, which corresponds to quinary value `14`.

The same applies to the `B` signals. `B` is `0100`, which is quinary 4. Since `14` is greater than `4`, `A>B`, so the `A>B` output is high (H), and the other 2 outputs are low.

You can apply the same procedure to determine the 3 outputs for the remaining times.

Alternately, you can use the TRUTH TABLE in the datasheet to determine the outputs based on the inputs. Looking at the MSB's only, `A3=1` and `B3=0`. Since `1>0`, this means `A3>B3`, therefore the `A>B` output is high (H). This corresponds to the top row in the table. In this case, there is no reason to even evaluate the remaining bits in `A` and `B`.

Words.

### via bytes

Meaning interface between PC and nucleus communicates via a byte-protocol context.